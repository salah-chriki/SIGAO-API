using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using sigao.api.Data;
using sigao.api.Extensions;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Operations;

/// <summary>Probes, the start-up configuration guard and the migration step (production-readiness audit 2026-11-14).</summary>
[Collection(ApiCollection.Name)]
public class HealthAndStartupTests(ApiFixture fixture)
{
    [Fact]
    public async Task Liveness_answers_without_a_session_and_without_touching_dependencies()
    {
        var response = await fixture.Factory.CreateClient().GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.Equal("Healthy", body["status"]!.GetValue<string>());
        Assert.Empty(body["checks"]!.AsArray());
    }

    [Fact]
    public async Task Readiness_reports_the_database_and_the_document_store()
    {
        var response = await fixture.Factory.CreateClient().GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var checks = JsonNode.Parse(await response.Content.ReadAsStringAsync())!["checks"]!.AsArray()
            .ToDictionary(c => c!["name"]!.GetValue<string>(), c => c!["status"]!.GetValue<string>());
        Assert.Equal("Healthy", checks["database"]);
        Assert.Equal("Healthy", checks["document-storage"]);
    }

    [Fact]
    public async Task With_the_database_down_the_api_is_alive_but_not_ready_and_says_which_dependency()
    {
        // same server, a database that does not exist: what the API sees when its database is offline or misnamed
        using var api = new ApiFactory("_ABSENT");
        var client = api.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);

        var text = await ready.Content.ReadAsStringAsync();
        var checks = JsonNode.Parse(text)!["checks"]!.AsArray();
        var database = checks.Single(c => c!["name"]!.GetValue<string>() == "database")!;
        Assert.Equal("Unhealthy", database["status"]!.GetValue<string>());
        Assert.Equal("unreachable", database["description"]!.GetValue<string>());
        Assert.Equal("Healthy", checks.Single(c => c!["name"]!.GetValue<string>() == "document-storage")!["status"]!.GetValue<string>());
        // nothing about where the database is
        Assert.DoesNotContain("Server=", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SQLEXPRESS", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CLEANUP_TEST", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task The_migration_step_reports_an_up_to_date_schema_and_refuses_a_missing_database()
    {
        Assert.Equal(0, await DatabaseMigrator.RunAsync(fixture.Factory.Services, dryRun: true));
        Assert.Equal(0, await DatabaseMigrator.RunAsync(fixture.Factory.Services, dryRun: false));

        // a mistyped database name must not create an empty database next to the real one
        using var absent = new ApiFactory("_ABSENT_MIGRATE");
        Assert.Equal(1, await DatabaseMigrator.RunAsync(absent.Services, dryRun: false));
        Assert.False(absent.WithDb(db => db.Database.CanConnect()));
    }

    [Fact]
    public async Task The_migration_step_accepts_the_retired_migration_and_refuses_an_unknown_one()
    {
        void History(string sql, string id) =>
            fixture.Factory.WithDb(db => db.Database.ExecuteSqlRaw(sql, id));
        const string add = "INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES ({0}, '9.0.0')";
        const string remove = "DELETE FROM __EFMigrationsHistory WHERE MigrationId = {0}";
        var retired = DatabaseMigrator.RetiredMigrations[0];
        try
        {
            // a database migrated by the release that still had AddOsDatesToContract
            History(add, retired);
            Assert.Equal(0, await DatabaseMigrator.RunAsync(fixture.Factory.Services, dryRun: true));
            // one that a newer release migrated is still refused
            History(add, "29990101000000_FromTheFuture");
            Assert.Equal(1, await DatabaseMigrator.RunAsync(fixture.Factory.Services, dryRun: true));
        }
        finally
        {
            History(remove, retired);
            History(remove, "29990101000000_FromTheFuture");
        }
    }

    private sealed class Env(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "sigao.api";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static IConfiguration Config(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.Select(v => KeyValuePair.Create(v.Key, v.Value))).Build();

    private static readonly (string, string?)[] Complete =
    [
        ("ConnectionStrings:DefaultConnection", "Server=db;Database=SIGAO;Trusted_Connection=True"),
        ("Jwt:SecretKey", new string('k', 48)),
        ("Jwt:Issuer", "sigao-api"),
        ("Jwt:Audience", "sigao-client"),
        ("DocumentManagement:StoragePath", @"D:\sigao\documents"),
        ("DocumentManagement:EnableVirusScan", "true"),
        ("Frontend:BaseUrl", "https://sigao.example.ma"),
        ("Smtp:Host", "smtp.example.ma"),
        ("AllowedHosts", "sigao.example.ma"),
    ];

    private static (string, string?)[] With(params (string Key, string? Value)[] overrides) =>
        Complete.Where(c => overrides.All(o => o.Key != c.Item1)).Concat(overrides.Select(o => (o.Key, o.Value))).ToArray();

    [Fact]
    public void A_complete_production_configuration_has_no_error_and_no_warning()
    {
        Assert.Empty(StartupConfiguration.Errors(Config(Complete), new Env("Production")));
        Assert.Empty(StartupConfiguration.Warnings(Config(Complete), new Env("Production")));
    }

    [Theory]
    [InlineData("ConnectionStrings:DefaultConnection", "", "ConnectionStrings:DefaultConnection")]
    [InlineData("Jwt:SecretKey", "", "Jwt:SecretKey")]
    [InlineData("Jwt:SecretKey", StartupConfiguration.CommittedJwtPlaceholder, "committed placeholder")]
    [InlineData("Jwt:SecretKey", "too-short", "shorter than 32")]
    [InlineData("Jwt:Issuer", "", "Jwt:Issuer")]
    [InlineData("DocumentManagement:StoragePath", "", "StoragePath")]
    [InlineData("DevTools:AllowHistoryDelete", "true", "AllowHistoryDelete")]
    public void Production_refuses_to_start_on_a_missing_or_unsafe_mandatory_setting(string key, string value, string expected)
    {
        var errors = StartupConfiguration.Errors(Config(With((key, value))), new Env("Production"));

        Assert.Contains(errors, e => e.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void No_environment_starts_without_a_connection_string_but_development_may_use_the_committed_key()
    {
        var dev = Config(With(("ConnectionStrings:DefaultConnection", null), ("Jwt:SecretKey", StartupConfiguration.CommittedJwtPlaceholder)));

        var errors = StartupConfiguration.Errors(dev, new Env("Development"));

        Assert.Single(errors);
        Assert.Contains("ConnectionStrings:DefaultConnection", errors[0], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Frontend:BaseUrl", "http://localhost:3000", "localhost")]
    [InlineData("Frontend:BaseUrl", "http://sigao.example.ma", "not HTTPS")]
    [InlineData("Smtp:Host", "sandbox.smtp.mailtrap.io", "Mailtrap")]
    [InlineData("DocumentManagement:StoragePath", "uploads/documents", "relative")]
    [InlineData("DocumentManagement:EnableVirusScan", "false", "EnableVirusScan")]
    [InlineData("AllowedHosts", "*", "AllowedHosts")]
    public void Production_warns_about_settings_that_look_like_a_development_machine(string key, string value, string expected)
    {
        var config = Config(With((key, value)));

        Assert.Contains(StartupConfiguration.Warnings(config, new Env("Production")), w => w.Contains(expected, StringComparison.Ordinal));
        Assert.Empty(StartupConfiguration.Warnings(config, new Env("Development")));
    }
}
