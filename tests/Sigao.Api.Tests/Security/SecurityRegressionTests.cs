using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Sigao.Api.Tests.Infrastructure;
using Sigao.Api.Tests.Projects;
using sigao.api.Models;

namespace Sigao.Api.Tests.Security;

/// <summary>
/// Security audit 2026-11 (SEC-xx in the audit report): each test reproduces one finding and fails on the code it
/// was written against. Every test builds its own data, so they can run in any order inside the shared database.
/// </summary>
[Collection(ApiCollection.Name)]
public class SecurityRegressionTests(ApiFixture fixture)
{
    private ApiFactory Api => fixture.Factory;

    private static MultipartFormDataContent UploadForm(string daoId, string fileName = "cps.pdf", string contentType = "application/pdf")
    {
        var file = new ByteArrayContent("%PDF-1.4 audit"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent
        {
            { file, "File", fileName },
            { new StringContent("CPS audit"), "Name" },
            { new StringContent("Cps"), "Category" },
            { new StringContent(daoId), "DaoId" },
        };
    }

    private async Task<(string ProjectId, JsonObject Document)> UploadToNewProject(string name)
    {
        var st = Api.ClientFor(Seed.St);
        var projectId = await ProjectApi.Create(st, name);
        var response = await st.PostAsync("/api/documents/upload", UploadForm(projectId));
        var body = (JsonObject)await Json.Read(response);
        return (projectId, body["document"]!.AsObject());
    }

    // SEC-01 (CWE-200/CWE-640): User entities, password hash and reset token included, are serialized to any
    // signed-in user; with the anonymous forgot-password endpoint that is an Admin account takeover.
    [Theory]
    [InlineData("/api/divisions/{division}/users")]
    [InlineData("/api/notifications/{notification}")]
    [InlineData("/api/notifications/project/{project}")]
    public async Task Credential_material_never_leaves_the_api(string endpointTemplate)
    {
        var victim = $"user-admin-sec-{Guid.NewGuid():N}"[..30];
        var token = $"leak-{Guid.NewGuid():N}";
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), $"SEC-01 {Guid.NewGuid():N}");
        var notificationId = Guid.NewGuid().ToString();
        Api.WithDb(db =>
        {
            db.Users.Add(new User
            {
                Id = victim, FullName = "Admin SEC-01", Email = $"{victim}@sigao.test", Role = "Admin", IsActive = true,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Old-Passw0rd!"), DirectionId = Seed.DirectionA, DivisionId = Seed.DivisionA,
                // what POST /api/auth/forgot-password (anonymous) leaves on the row
                PasswordResetToken = token, PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1),
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            });
            db.Notifications.Add(new Notification { Id = notificationId, UserId = victim, ActorId = null, ProjectId = projectId, Message = "SEC-01", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            return db.SaveChanges();
        });

        var url = endpointTemplate.Replace("{division}", Seed.DivisionA).Replace("{notification}", notificationId).Replace("{project}", projectId);
        var text = await (await Api.ClientFor(Seed.Tp).GetAsync(url)).Content.ReadAsStringAsync();

        Assert.DoesNotContain(token, text);
        Assert.DoesNotContain("passwordHash", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("passwordResetToken", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_low_privilege_user_cannot_take_over_an_admin_account()
    {
        var victim = $"user-admin-ato-{Guid.NewGuid():N}"[..30];
        Api.WithDb(db =>
        {
            db.Users.Add(new User
            {
                Id = victim, FullName = "Admin ATO", Email = $"{victim}@sigao.test", Role = "Admin", IsActive = true,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Old-Passw0rd!"), DirectionId = Seed.DirectionA, DivisionId = Seed.DivisionA,
                PasswordResetToken = Convert.ToBase64String(Guid.NewGuid().ToByteArray()), PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1),
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            });
            return db.SaveChanges();
        });

        // TP reads the division's members and picks the pending reset token out of the response
        var division = await Api.ClientFor(Seed.Tp).GetAsync($"/api/divisions/{Seed.DivisionA}/users");
        var users = JsonNode.Parse(await division.Content.ReadAsStringAsync())?["users"]?.AsArray();
        var leaked = users?.FirstOrDefault(u => u!["id"]!.GetValue<string>() == victim)?["passwordResetToken"]?.GetValue<string>();

        var anonymous = Api.CreateClient();
        await anonymous.PostAsync("/api/auth/reset-password-with-token", Json.Body(new { token = leaked ?? "none", newPassword = "Pwned-Passw0rd!" }));
        var login = await anonymous.PostAsync("/api/auth/login", Json.Body(new { email = $"{victim}@sigao.test", password = "Pwned-Passw0rd!" }));

        Assert.NotEqual(HttpStatusCode.OK, login.StatusCode);
    }

    // SEC-02 (CWE-798/CWE-321): the signing key committed in appsettings.json is accepted outside Development.
    [Fact]
    public void The_api_refuses_to_start_outside_development_with_the_committed_jwt_key()
    {
        using var production = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Production");
            b.UseSetting("ConnectionStrings:DefaultConnection", ApiFactory.ConnectionString);
        });
        var refused = Assert.ThrowsAny<Exception>(() => production.CreateClient());
        Assert.Contains("Jwt:SecretKey", refused.ToString());
    }

    // SEC-01 fix check: with the token stored hashed, the e-mailed token still resets the password, once.
    [Fact]
    public async Task The_emailed_reset_token_still_works_once()
    {
        var id = $"user-sec01-ok-{Guid.NewGuid():N}"[..26];
        Api.WithDb(db =>
        {
            db.Users.Add(new User { Id = id, FullName = "SEC-01 ok", Email = $"{id}@sigao.test", Role = "ST", IsActive = true, PasswordHash = BCrypt.Net.BCrypt.HashPassword("Old-Passw0rd!"), DirectionId = Seed.DirectionA, DivisionId = Seed.DivisionA, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            return db.SaveChanges();
        });
        var mail = new CapturingEmail();
        using var api = Api.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddScoped<sigao.api.Interfaces.IEmailService>(_ => mail)));
        var client = api.CreateClient();

        await client.PostAsync("/api/auth/forgot-password", Json.Body(new { email = $"{id}@sigao.test" }));
        Assert.NotNull(mail.Token);
        Assert.NotEqual(mail.Token, Api.WithDb(db => db.Users.Single(u => u.Id == id).PasswordResetToken));

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/auth/reset-password-with-token", Json.Body(new { token = mail.Token, newPassword = "New-Passw0rd!" }))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/auth/reset-password-with-token", Json.Body(new { token = mail.Token, newPassword = "Other-Passw0rd!" }))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/auth/login", Json.Body(new { email = $"{id}@sigao.test", password = "New-Passw0rd!" }))).StatusCode);
    }

    private sealed class CapturingEmail : sigao.api.Interfaces.IEmailService
    {
        public string? Token { get; private set; }
        public Task SendPasswordResetEmailAsync(string email, string resetToken) { Token = resetToken; return Task.CompletedTask; }
    }

    // SEC-03 (CWE-306/CWE-862): stored documents are served by the static file middleware to anyone.
    [Fact]
    public async Task Stored_files_are_not_served_without_authentication()
    {
        var (_, document) = await UploadToNewProject($"SEC-03 {Guid.NewGuid():N}");
        // The test host stores under uploads/documents/run-<id> and the static root is that folder, so the stored URL
        // carries one extra segment compared to production (StoragePath "uploads/documents"): drop it.
        var url = string.Join('/', document["url"]!.GetValue<string>().Split('/').Where(s => !s.StartsWith("run-")));
        var response = await Api.CreateClient().GetAsync(url);
        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    // SEC-04 (CWE-22): DaoId is used as a directory name, so an upload can be written outside the storage root.
    [Theory]
    [InlineData("../../sec04-escape-{0}")]
    [InlineData("{1}")]
    public async Task An_upload_cannot_be_written_outside_the_storage_root(string daoIdTemplate)
    {
        var marker = Guid.NewGuid().ToString("N");
        var absolute = Path.Combine(Path.GetTempPath(), $"sec04-abs-{marker}");
        var daoId = string.Format(daoIdTemplate, marker, absolute);
        var escapedTo = Path.IsPathRooted(daoId) ? daoId : Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "uploads/documents/run-x", daoId));
        try
        {
            var response = await Api.ClientFor(Seed.Tp).PostAsync("/api/documents/upload", UploadForm(daoId));
            Assert.False(Directory.Exists(escapedTo), $"upload created {escapedTo} with [{string.Join(", ", Directory.Exists(escapedTo) ? Directory.GetFiles(escapedTo).Select(Path.GetFileName) : [])}] ({(int)response.StatusCode} {await response.Content.ReadAsStringAsync()})");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        finally
        {
            if (Directory.Exists(escapedTo)) Directory.Delete(escapedTo, recursive: true);
        }
    }

    // SEC-05 (CWE-639): documents ignore the project scope every project endpoint enforces (B15).
    [Fact]
    public async Task Documents_of_another_direction_are_neither_listed_nor_downloadable()
    {
        var (projectId, document) = await UploadToNewProject($"SEC-05 {Guid.NewGuid():N}");
        var outsider = Api.ClientFor(Seed.OtherSt);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync($"/api/projects/{projectId}")).StatusCode); // the policy

        var listed = await (await outsider.GetAsync($"/api/documents/dao/{projectId}")).Content.ReadAsStringAsync();
        var searched = await (await outsider.GetAsync("/api/documents?limit=100")).Content.ReadAsStringAsync();
        var download = await outsider.GetAsync($"/api/documents/{document["id"]}/download");

        Assert.DoesNotContain(document["id"]!.GetValue<string>(), listed);
        Assert.DoesNotContain(document["id"]!.GetValue<string>(), searched);
        Assert.NotEqual(HttpStatusCode.OK, download.StatusCode);
        Assert.NotEqual(HttpStatusCode.Created, (await outsider.PostAsync("/api/documents/upload", UploadForm(projectId))).StatusCode);
    }

    // SEC-06 (CWE-639/CWE-345): notifications have no ownership checks, and the sender is whatever the client says.
    [Fact]
    public async Task Notifications_belong_to_their_recipient_and_carry_the_real_sender()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), $"SEC-06 {Guid.NewGuid():N}");
        var created = (await Json.Read(await Api.ClientFor(Seed.Sm).PostAsync("/api/notifications",
            Json.Body(new { userId = Seed.St, actorId = Seed.Admin, projectId, message = "Validé par l'administrateur" })))).AsArray();
        var id = created[0]!["id"]!.GetValue<string>();
        Assert.Equal(Seed.Sm, created[0]!["actorId"]!.GetValue<string>());

        var outsider = Api.ClientFor(Seed.OtherSt);
        Assert.DoesNotContain(id, await (await outsider.GetAsync("/api/notifications")).Content.ReadAsStringAsync());
        Assert.NotEqual(HttpStatusCode.OK, (await outsider.GetAsync($"/api/notifications/{id}")).StatusCode);
        Assert.DoesNotContain(id, await (await outsider.GetAsync($"/api/notifications/project/{projectId}")).Content.ReadAsStringAsync());
        Assert.NotEqual(HttpStatusCode.NoContent, (await outsider.DeleteAsync($"/api/notifications/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.PostAsync("/api/notifications",
            Json.Body(new { userId = Seed.St, projectId, message = "hors périmètre" }))).StatusCode);
    }

    // SEC-07 (CWE-200): GET /api/data/all returns every user and every notification to any role.
    [Fact]
    public async Task Data_all_returns_no_more_users_than_the_scoped_user_list()
    {
        var outsider = Api.ClientFor(Seed.OtherSt);
        var scoped = await (await outsider.GetAsync("/api/users")).Content.ReadAsStringAsync();
        var all = await (await outsider.GetAsync("/api/data/all")).Content.ReadAsStringAsync();
        Assert.DoesNotContain($"{Seed.St}@sigao.test", scoped); // the policy
        Assert.DoesNotContain($"{Seed.St}@sigao.test", all);
    }

    // SEC-08 (CWE-862): the Admin guard on DELETE /api/projectMasters/{id} was dropped in d24f867.
    [Fact]
    public async Task Only_an_admin_deletes_a_project_master()
    {
        var id = $"pm-sec08-{Guid.NewGuid():N}"[..20];
        Api.WithDb(db =>
        {
            db.ProjectMasters.Add(new ProjectMaster { Id = id, Identifier = id, Title = "SEC-08", Description = "", DivisionId = Seed.DivisionA, Priority = "Moyenne", Nature = "Travaux", PassationMode = "AO", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            return db.SaveChanges();
        });
        var response = await Api.ClientFor(Seed.Tp).DeleteAsync($"/api/projectMasters/{id}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(Api.WithDb(db => db.ProjectMasters.Any(p => p.Id == id)));
    }

    // SEC-08 variant (CWE-639): an ST edits another direction's project master; the list endpoints are scoped.
    [Fact]
    public async Task An_st_edits_only_project_masters_in_scope()
    {
        var id = $"pm-sec08v-{Guid.NewGuid():N}"[..20];
        Api.WithDb(db =>
        {
            db.ProjectMasters.Add(new ProjectMaster { Id = id, Identifier = id, Title = "SEC-08v", Description = "", DivisionId = Seed.DivisionA, Priority = "Moyenne", Nature = "Travaux", PassationMode = "AO", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            return db.SaveChanges();
        });
        var outsider = Api.ClientFor(Seed.OtherSt);
        await outsider.PatchAsync($"/api/projectMasters/{id}", Json.Body(new { id, identifier = id, title = "modifié hors périmètre", description = "", divisionId = Seed.DivisionA, priority = "Moyenne", nature = "Travaux", passationMode = "AO" }));
        Assert.Equal("SEC-08v", Api.WithDb(db => db.ProjectMasters.AsNoTracking().Single(p => p.Id == id).Title));
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync($"/api/projectMasters/{id}")).StatusCode);
    }

    // SEC-01 variant (CWE-200): division membership (names, e-mails, roles) of any division; GET /api/users is scoped.
    [Fact]
    public async Task Division_members_are_listed_only_within_scope()
    {
        var text = await (await Api.ClientFor(Seed.OtherSt).GetAsync($"/api/divisions/{Seed.DivisionA}/users")).Content.ReadAsStringAsync();
        Assert.DoesNotContain($"{Seed.St}@sigao.test", text);
    }

    // SEC-09 (CWE-639): markets (awardee, amounts) of any project, and market creation on any project.
    [Fact]
    public async Task Markets_of_another_direction_are_out_of_reach()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), $"SEC-09 {Guid.NewGuid():N}");
        var outsider = Api.ClientFor(Seed.OtherSt);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync($"/api/markets/project/{projectId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.PostAsync($"/api/markets/project/{projectId}/create", null)).StatusCode);
    }

    // SEC-10 (CWE-602/CWE-863): the workflow is enforced only by the role views; the API takes any change from any
    // in-scope role. TP (read-only in the UI) publishes a DAO here. Fails on the code it was written against; skipped
    // until the role × stage × field matrix exists server-side (it needs the product owner, see the audit report).
    [Fact(Skip = "SEC-10: open, needs the server-side role/stage matrix")]
    public async Task A_read_only_role_cannot_move_a_dao_through_the_workflow()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), $"SEC-10 {Guid.NewGuid():N}");
        var body = await ProjectApi.Full(Api.ClientFor(Seed.Tp), projectId);
        body["dao"]!["stage"] = "PUBLICATION";
        body["history"] = new JsonArray();
        var response = await Api.ClientFor(Seed.Tp).PatchAsync($"/api/projects/{projectId}", Json.Body(body));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("ELABORATION", Api.WithDb(db => db.Daos.Single(d => d.ProjectId == projectId).Stage));
    }

    // SEC-11 (CWE-613): a deactivated user keeps full access until the 24 h token expires.
    [Fact]
    public async Task A_deactivated_user_loses_access_immediately()
    {
        var id = $"user-sec11-{Guid.NewGuid():N}"[..24];
        Api.WithDb(db =>
        {
            db.Users.Add(new User { Id = id, FullName = "SEC-11", Email = $"{id}@sigao.test", PasswordHash = "x", Role = "ST", IsActive = true, DirectionId = Seed.DirectionA, DivisionId = Seed.DivisionA, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            db.UserProjectAccess.Add(new UserProjectAccess { Id = $"acc-{id}", UserId = id, DirectionId = Seed.DirectionA, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            return db.SaveChanges();
        });
        var client = Api.ClientFor(id);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/projects")).StatusCode);

        Api.WithDb(db => db.Users.Where(u => u.Id == id).ExecuteUpdate(s => s.SetProperty(u => u.IsActive, false)));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/projects")).StatusCode);
    }

    // Hardening: the anonymous auth endpoints are rate limited per client.
    [Fact]
    public async Task Anonymous_auth_endpoints_are_rate_limited()
    {
        using var limited = Api.WithWebHostBuilder(b => b.UseSetting("Security:AuthRateLimitPerMinute", "3"));
        var client = limited.CreateClient();
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 6; i++)
            statuses.Add((await client.PostAsync("/api/auth/login", Json.Body(new { email = "nobody@sigao.test", password = "Wrong-Passw0rd!" }))).StatusCode);
        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
        Assert.DoesNotContain(HttpStatusCode.TooManyRequests, statuses.Take(3));
    }

    // Hardening: only the configured front end may call the API from a browser.
    [Fact]
    public async Task Cors_admits_only_the_configured_front_end()
    {
        async Task<string?> AllowedOrigin(string origin)
        {
            var request = new HttpRequestMessage(HttpMethod.Options, "/api/projects");
            request.Headers.Add("Origin", origin);
            request.Headers.Add("Access-Control-Request-Method", "GET");
            var response = await Api.CreateClient().SendAsync(request);
            return response.Headers.TryGetValues("Access-Control-Allow-Origin", out var v) ? v.Single() : null;
        }
        Assert.Equal("http://localhost:3000", await AllowedOrigin("http://localhost:3000"));
        Assert.Null(await AllowedOrigin("https://evil.example"));
    }
}
