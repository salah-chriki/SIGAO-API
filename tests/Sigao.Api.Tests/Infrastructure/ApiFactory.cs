using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using sigao.api.Data;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace Sigao.Api.Tests.Infrastructure;

/// <summary>
/// The real API (Program, DI, EF Core on SQL Server, JWT auth) against a throwaway database, for characterization
/// tests (cleanup Phase 3). The database is dropped and rebuilt from the migrations once per test run, then seeded
/// with reference data: one user per role with access to direction A, and one user scoped to direction B only.
///
/// Connection string: SIGAO_TEST_DB (defaults to the local SQL Server Express instance, database
/// SIGAO_DB_CLEANUP_TEST_{process id}, so parallel runs such as Stryker.NET's don't share one). The database is
/// dropped at the start and at the end of the run: never point SIGAO_TEST_DB at a database you want to keep.
/// </summary>
public sealed class ApiFactory(string databaseSuffix = "", IReadOnlyDictionary<string, string>? settings = null) : WebApplicationFactory<Program>
{
    public static readonly string ConnectionString =
        Environment.GetEnvironmentVariable("SIGAO_TEST_DB")
        ?? $@"Server=.\SQLEXPRESS01;Database=SIGAO_DB_CLEANUP_TEST_{Environment.ProcessId};Trusted_Connection=True;TrustServerCertificate=True";

    /// <summary>This factory's database: the run's database, plus a suffix for a fixture with other settings.</summary>
    public string Connection { get; } = databaseSuffix == ""
        ? ConnectionString
        : new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionString).InitialCatalog + databaseSuffix }.ConnectionString;

    // Relative to the working directory, like production ("uploads/documents"); the test process runs in its own
    // build output folder, so nothing lands in the repository. The run folder is removed on dispose.
    private readonly string _storage = $"uploads/documents/run-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // Program.cs reads these while building, before ConfigureAppConfiguration sources apply: UseSetting goes in early
        foreach (var (key, value) in new Dictionary<string, string>
        {
            ["ConnectionStrings:DefaultConnection"] = Connection,
            ["FileStorage:StoragePath"] = _storage,
            ["DocumentManagement:StoragePath"] = _storage,
            ["Serilog:MinimumLevel:Default"] = "Warning",
            ["Security:AuthRateLimitPerMinute"] = "100000", // the rate-limit test builds its own host
            ["Security:AuthRateLimitGlobalPerMinute"] = "100000",
            ["Consultation:SubmissionsPerHour"] = "100000", // the consultation tests submit often; one test sets its own limit
            // the workflow suites move dossiers without per-version reviews; DocumentReviewsTests turns them on
            ["DocumentManagement:VersionReviewsRequired"] = "false",
        }.Concat(settings ?? new Dictionary<string, string>()))
            builder.UseSetting(key, value);
        // the workflow reads today from this clock: stage thresholds and the bid-opening date stay put in snapshots
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock));
    }

    /// <summary>The API's clock for the whole run (see <see cref="PinnedClock"/>).</summary>
    public static readonly PinnedClock Clock = new(PinnedClock.Start());

    /// <summary>Today by the API's clock (local calendar day, as ProjectHistoryService validates action dates).</summary>
    public static DateTime Today => Clock.GetLocalNow().Date;

    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (!db.Database.GetConnectionString()!.Contains("CLEANUP_TEST", StringComparison.OrdinalIgnoreCase)
            && Environment.GetEnvironmentVariable("SIGAO_TEST_DB") == null)
            throw new InvalidOperationException("Refusing to drop a database that is not the cleanup test database.");
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
        Seed.Apply(db);
        await db.SaveChangesAsync();
    }

    public async Task DropDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureDeletedAsync();
    }

    /// <summary>A client authenticated as a seeded user, with a token minted by the app's own JwtService.</summary>
    public HttpClient ClientFor(string userId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var u = db.Users.AsNoTracking().Single(x => x.Id == userId);
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtService>();
        var token = jwt.GenerateToken(new UserDto
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email,
            Role = u.Role,
            IsActive = u.IsActive,
            DirectionId = u.DirectionId,
            DivisionId = u.DivisionId,
        });
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public T WithDb<T>(Func<AppDbContext, T> read)
    {
        using var scope = Services.CreateScope();
        return read(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { Directory.Delete(Path.Combine(Directory.GetCurrentDirectory(), _storage), recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}

/// <summary>Reference data every test can rely on. Ids are readable so snapshots show who is who.</summary>
public static class Seed
{
    public const string DirectionA = "dir-a", DirectionB = "dir-b", DivisionA = "div-a", DivisionB = "div-b";
    // C: the summary filter test's projects; D: the process-overview test's (aggregates need a direction of their own)
    public const string DirectionC = "dir-c", DirectionD = "dir-d", DivisionC = "div-c", DivisionD = "div-d";
    public const string ProjectMaster = "pm-1", ProjectMaster2 = "pm-2";
    public const string Admin = "user-admin", St = "user-st", Sm = "user-sm", Ce = "user-ce", Sb = "user-sb",
        Sor = "user-sor", Tp = "user-tp", OtherSt = "user-st-b", NoAccess = "user-none", StD = "user-st-d";

    public static void Apply(AppDbContext db)
    {
        var at = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        db.Directions.AddRange(
            new Direction { Id = DirectionA, Name = "Direction A", Abbreviation = "DA", CreatedAt = at, UpdatedAt = at },
            new Direction { Id = DirectionB, Name = "Direction B", Abbreviation = "DB", CreatedAt = at, UpdatedAt = at },
            new Direction { Id = DirectionC, Name = "Direction C", Abbreviation = "DC", CreatedAt = at, UpdatedAt = at },
            new Direction { Id = DirectionD, Name = "Direction D", Abbreviation = "DD", CreatedAt = at, UpdatedAt = at });
        db.Divisions.AddRange(
            new Division { Id = DivisionA, Name = "Division A", Abbreviation = "DivA", DirectionId = DirectionA, CreatedAt = at, UpdatedAt = at },
            new Division { Id = DivisionB, Name = "Division B", Abbreviation = "DivB", DirectionId = DirectionB, CreatedAt = at, UpdatedAt = at },
            new Division { Id = DivisionC, Name = "Division C", Abbreviation = "DivC", DirectionId = DirectionC, CreatedAt = at, UpdatedAt = at },
            new Division { Id = DivisionD, Name = "Division D", Abbreviation = "DivD", DirectionId = DirectionD, CreatedAt = at, UpdatedAt = at });
        db.ProjectMasters.AddRange(
            new ProjectMaster
            {
                Id = ProjectMaster,
                Identifier = "PM-2026-01",
                Title = "Programme froid 2026",
                Description = "Chaîne du froid",
                DivisionId = DivisionA,
                Priority = "Moyenne",
                Nature = "Travaux",
                PassationMode = "AO",
                ExpectedLaunchDate = new DateTime(2026, 4, 1),
                CreatedAt = at,
                UpdatedAt = at,
            },
            new ProjectMaster
            {
                Id = ProjectMaster2,
                Identifier = "PM-2026-02",
                Title = "Programme eau 2026",
                Description = "Réseau d'eau",
                DivisionId = DivisionC,
                Priority = "Élevée",
                Nature = "Fournitures",
                PassationMode = "AO",
                ExpectedLaunchDate = new DateTime(2026, 9, 1),
                CreatedAt = at,
                UpdatedAt = at,
            });

        void user(string id, string role, string direction, string division, bool access = true)
        {
            db.Users.Add(new User
            {
                Id = id,
                FullName = $"{role} {id}",
                Email = $"{id}@sigao.test",
                PasswordHash = "x",
                Role = role,
                IsActive = true,
                DirectionId = direction,
                DivisionId = division,
                CreatedAt = at,
                UpdatedAt = at,
            });
            if (access)
                db.UserProjectAccess.Add(new UserProjectAccess { Id = $"acc-{id}", UserId = id, DirectionId = direction, CreatedAt = at, UpdatedAt = at });
        }
        user(Admin, "Admin", DirectionA, DivisionA, access: false);
        user(St, "ST", DirectionA, DivisionA);
        user(Sm, "SM", DirectionA, DivisionA);
        user(Ce, "CE", DirectionA, DivisionA);
        user(Sb, "SB", DirectionA, DivisionA);
        user(Sor, "SOR", DirectionA, DivisionA);
        user(Tp, "TP", DirectionA, DivisionA);
        user(OtherSt, "ST", DirectionB, DivisionB);
        user(NoAccess, "ST", DirectionA, DivisionA, access: false);
        user(StD, "ST", DirectionD, DivisionD);
    }
}

/// <summary>One database and one API for the whole run; tests in this collection run one after another.</summary>
public sealed class ApiFixture : IAsyncLifetime
{
    // v2 is the default now; the workflow tests on this fixture pin the original document rules, v2 has DossierV2Fixture
    public ApiFactory Factory { get; } = new("", new Dictionary<string, string> { ["DocumentManagement:DossierV2Enabled"] = "false" });
    public Task InitializeAsync() => Factory.InitializeDatabaseAsync();
    public async Task DisposeAsync()
    {
        await Factory.DropDatabaseAsync();
        Factory.Dispose();
    }
}

/// <summary>The same API with "Documents du DAO" v2 on (DocumentManagement:DossierV2Enabled), on its own database.</summary>
public sealed class DossierV2Fixture : IAsyncLifetime
{
    public ApiFactory Factory { get; } = new("_V2", new Dictionary<string, string> { ["DocumentManagement:DossierV2Enabled"] = "true" });
    public Task InitializeAsync() => Factory.InitializeDatabaseAsync();
    public async Task DisposeAsync()
    {
        await Factory.DropDatabaseAsync();
        Factory.Dispose();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}

[CollectionDefinition(Name)]
public sealed class DossierV2Collection : ICollectionFixture<DossierV2Fixture>
{
    public const string Name = "api-dossier-v2";
}
