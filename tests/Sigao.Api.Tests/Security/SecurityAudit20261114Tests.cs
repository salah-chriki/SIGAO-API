using System.Net;
using Microsoft.AspNetCore.Hosting;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.TestHost;
using Sigao.Api.Tests.Infrastructure;
using Sigao.Api.Tests.Projects;
using sigao.api.Models;

namespace Sigao.Api.Tests.Security;

/// <summary>
/// Security audit 2026-11-14 (SIGAO-API/audit/REPORT-2026-11-14.md): one test per finding. Each one checks the
/// refusal and, where there is one, the legitimate use next to it. Every test builds its own data.
/// </summary>
[Collection(ApiCollection.Name)]
public class SecurityAudit20261114Tests(ApiFixture fixture)
{
    private ApiFactory Api => fixture.Factory;

    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..(prefix.Length + 13)];

    private string AddUser(string role, string password = "Old-Passw0rd!", bool active = true, DateTime? lockedUntil = null)
    {
        var id = Unique("user-a14");
        Api.WithDb(db =>
        {
            db.Users.Add(new User
            {
                Id = id, FullName = $"Audit {role}", Email = $"{id}@sigao.test", Role = role, IsActive = active,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, 4), DirectionId = Seed.DirectionA, DivisionId = Seed.DivisionA,
                LockedUntil = lockedUntil, FailedLoginAttempts = lockedUntil == null ? 0 : 5,
                PasswordLastChangedAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            });
            db.UserProjectAccess.Add(new UserProjectAccess { Id = $"acc-{id}", UserId = id, DirectionId = Seed.DirectionA, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            return db.SaveChanges();
        });
        return id;
    }

    private async Task<HttpClient> SignIn(string userId, string password = "Old-Passw0rd!")
    {
        var client = Api.CreateClient();
        var response = await client.PostAsync("/api/auth/login", Json.Body(new { email = $"{userId}@sigao.test", password }));
        var token = (await Json.Read(response))["token"]!.GetValue<string>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    // ---- A14-01 (High, CWE-915): POST /api/projectMasters binds the EF entity; EF inserted the nested graph -------

    [Fact]
    public async Task A_project_master_body_cannot_create_accounts_divisions_or_dossiers()
    {
        var smuggledUser = Unique("user-smuggled");
        var smuggledDivision = Unique("div-smuggled");
        var smuggledProject = Unique("proj-smuggled");
        var body = new
        {
            identifier = Unique("PM-A14"),
            title = "Programme audit",
            description = "",
            divisionId = Seed.DivisionA,
            priority = "Moyenne",
            nature = "Travaux",
            passationMode = "AO",
            expectedLaunchDate = "2026-12-01",
            division = new
            {
                id = smuggledDivision, name = "Smuggled", abbreviation = "SMG", directionId = Seed.DirectionA,
                users = new[] { new { id = smuggledUser, fullName = "Smuggled admin", email = $"{smuggledUser}@sigao.test", role = "Admin", isActive = true } },
            },
            projects = new[]
            {
                new
                {
                    id = smuggledProject, initiatorId = Seed.St, directionId = Seed.DirectionB, divisionId = Seed.DivisionB,
                    dao = new { title = "Dossier injecté", stage = "EXECUTION", isPublished = true, daoSigned = true, priority = "Moyenne", nature = "Travaux", passationMode = "AO", expectedLaunchDate = "2026-12-01" },
                },
            },
        };

        var response = await Api.ClientFor(Seed.St).PostAsync("/api/projectMasters", Json.Body(body));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode); // the master itself is still created
        Assert.False(Api.WithDb(db => db.Users.Any(u => u.Id == smuggledUser)), "a user was created through the master's division");
        Assert.False(Api.WithDb(db => db.Divisions.Any(d => d.Id == smuggledDivision)), "a division was created through the master");
        Assert.False(Api.WithDb(db => db.Projects.Any(p => p.Id == smuggledProject)), "a dossier was created through the master");
    }

    // ---- A14-02 (High, CWE-915): POST /api/projects/with-documents deserializes the Project entity -----------------

    [Fact]
    public async Task A_dossier_created_with_documents_cannot_create_an_account()
    {
        var smuggledUser = Unique("user-smuggled");
        var smuggledDirection = Unique("dir-smuggled");
        var project = new
        {
            projectMasterId = Seed.ProjectMaster,
            initiatorId = Seed.St,
            directionId = Seed.DirectionA,
            divisionId = Seed.DivisionA,
            initiator = new { id = smuggledUser, fullName = "Smuggled admin", email = $"{smuggledUser}@sigao.test", role = "Admin", isActive = true },
            direction = new { id = smuggledDirection, name = "Smuggled", abbreviation = "SMG" },
            dao = new { title = "Dossier A14-02", description = "", stage = "ELABORATION", priority = "Moyenne", nature = "Travaux", passationMode = "AO", expectedLaunchDate = "2026-12-01", lots = new[] { new { lotNumber = "1", title = "Lot", description = "", estimatedBudget = 10 } } },
        };
        var form = new MultipartFormDataContent { { new StringContent(JsonSerializer.Serialize(project, Json.Web)), "ProjectData" } };

        var response = await Api.ClientFor(Seed.St).PostAsync("/api/projects/with-documents", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode); // the dossier itself is still created
        var created = (await Json.Read(response))["id"]!.GetValue<string>();
        Assert.False(Api.WithDb(db => db.Users.Any(u => u.Id == smuggledUser)), "a user was created through the dossier's initiator");
        Assert.False(Api.WithDb(db => db.Directions.Any(d => d.Id == smuggledDirection)), "a direction was created through the dossier");
        Assert.Equal(Seed.St, Api.WithDb(db => db.Projects.Single(p => p.Id == created).InitiatorId));
        Assert.Equal(Seed.DirectionA, Api.WithDb(db => db.Projects.Single(p => p.Id == created).DirectionId));
    }

    // ---- A14-03 (High, CWE-269/CWE-178): role spelling let a user manager make an Admin ---------------------------

    [Theory]
    [InlineData("admin")]
    [InlineData("ADMIN")]
    [InlineData(" Admin ")]
    [InlineData("functionaladmin")]
    public async Task A_user_manager_cannot_grant_an_admin_role_by_changing_its_spelling(string role)
    {
        var manager = Api.ClientFor(AddUser("FunctionalAdmin"));
        var email = $"{Unique("new")}@sigao.test";

        var viaUsers = await manager.PostAsync("/api/users", Json.Body(new { email, password = "Strong-Passw0rd!", fullName = "Escalade", role, directionId = Seed.DirectionA, divisionId = Seed.DivisionA }));
        var viaAuth = await manager.PostAsync("/api/auth/create-user", Json.Body(new { email = "b" + email, password = "Strong-Passw0rd!", fullName = "Escalade", role, directionId = Seed.DirectionA, divisionId = Seed.DivisionA }));

        Assert.Equal(HttpStatusCode.Forbidden, viaUsers.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, viaAuth.StatusCode);
        Assert.False(Api.WithDb(db => db.Users.Any(u => u.Email == email || u.Email == "b" + email)));
    }

    [Fact]
    public async Task A_user_manager_still_creates_ordinary_accounts_stored_in_the_canonical_spelling()
    {
        var manager = Api.ClientFor(AddUser("FunctionalAdmin"));
        var email = $"{Unique("new")}@sigao.test";

        var created = await manager.PostAsync("/api/users", Json.Body(new { email, password = "Strong-Passw0rd!", fullName = "Agent ST", role = "st", directionId = Seed.DirectionA, divisionId = Seed.DivisionA }));
        var unknown = await manager.PostAsync("/api/users", Json.Body(new { email = "x" + email, password = "Strong-Passw0rd!", fullName = "Agent", role = "Superuser", directionId = Seed.DirectionA, divisionId = Seed.DivisionA }));
        var weak = await manager.PostAsync("/api/users", Json.Body(new { email = "w" + email, password = "weakpassword", fullName = "Agent", role = "ST", directionId = Seed.DirectionA, divisionId = Seed.DivisionA }));

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("ST", Api.WithDb(db => db.Users.Single(u => u.Email == email).Role));
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
    }

    [Fact]
    public async Task An_account_stored_with_a_variant_spelling_does_not_pass_admin_only_endpoints()
    {
        var variant = AddUser("admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(variant).GetAsync("/api/audit-logs")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.Admin).GetAsync("/api/audit-logs")).StatusCode);
    }

    // ---- A14-04 (High, CWE-613): sign-out, password changes and role changes did not end existing tokens ---------

    [Fact]
    public async Task Sign_out_ends_the_token_and_the_next_sign_in_works()
    {
        var id = AddUser("ST");
        var client = await SignIn(id);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/users/me")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/auth/logout", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/users/me")).StatusCode);
        var again = await SignIn(id); // within the same second as the sign-out
        Assert.Equal(HttpStatusCode.OK, (await again.GetAsync("/api/auth/users/me")).StatusCode);
    }

    [Fact]
    public async Task A_password_change_ends_the_other_sessions()
    {
        var id = AddUser("ST");
        var stolen = await SignIn(id);
        var owner = await SignIn(id);

        var change = await owner.PostAsync("/api/auth/change-password", Json.Body(new { currentPassword = "Old-Passw0rd!", newPassword = "New-Passw0rd!2", confirmPassword = "New-Passw0rd!2" }));
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await stolen.GetAsync("/api/auth/users/me")).StatusCode);
        var fresh = await SignIn(id, "New-Passw0rd!2");
        Assert.Equal(HttpStatusCode.OK, (await fresh.GetAsync("/api/auth/users/me")).StatusCode);
    }

    [Fact]
    public async Task A_demoted_admin_loses_admin_access_at_once()
    {
        var id = AddUser("Admin");
        var client = Api.ClientFor(id); // token says Admin
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/audit-logs")).StatusCode);

        Api.WithDb(db => db.Users.Where(u => u.Id == id).ExecuteUpdate(s => s.SetProperty(u => u.Role, "TP")));

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/audit-logs")).StatusCode);
    }

    // ---- A14-05 (Medium, CWE-204): the login answer told which e-mails have an account -----------------------------

    [Fact]
    public async Task Login_answers_alike_for_unknown_locked_and_deactivated_accounts_with_a_wrong_password()
    {
        var locked = AddUser("ST", lockedUntil: DateTime.UtcNow.AddMinutes(15));
        var inactive = AddUser("ST", active: false);
        var anonymous = Api.CreateClient();

        async Task<(HttpStatusCode, string)> Login(string email, string password)
        {
            var r = await anonymous.PostAsync("/api/auth/login", Json.Body(new { email, password }));
            return (r.StatusCode, await r.Content.ReadAsStringAsync());
        }

        var unknown = await Login($"{Unique("nobody")}@sigao.test", "Wrong-Passw0rd!");
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.Item1);
        Assert.Equal(unknown, await Login($"{locked}@sigao.test", "Wrong-Passw0rd!"));
        Assert.Equal(unknown, await Login($"{locked}@sigao.test", "Old-Passw0rd!")); // the lockout is no password oracle
        Assert.Equal(unknown, await Login($"{inactive}@sigao.test", "Wrong-Passw0rd!"));

        // the holder of a deactivated account, password proven, is still told why
        var holder = await Login($"{inactive}@sigao.test", "Old-Passw0rd!");
        Assert.Equal(HttpStatusCode.Unauthorized, holder.Item1);
        Assert.Contains("inactive", holder.Item2, StringComparison.OrdinalIgnoreCase);
    }

    // ---- A14-14 (Low, CWE-208 / CWE-799): reset e-mails timed the answer, and could be repeated without limit ------

    private sealed class CountingEmail : sigao.api.Interfaces.IEmailService
    {
        private int _count;
        public int Count => Volatile.Read(ref _count);
        public TimeSpan Delay { get; init; }
        public async Task SendPasswordResetEmailAsync(string email, string token)
        {
            await Task.Delay(Delay);
            Interlocked.Increment(ref _count);
        }
    }

    [Fact]
    public async Task Forgot_password_answers_before_the_mail_server_and_mails_an_address_once_a_minute()
    {
        var id = AddUser("ST");
        var mail = new CountingEmail { Delay = TimeSpan.FromSeconds(3) }; // a slow mail server
        using var api = Api.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddScoped<sigao.api.Interfaces.IEmailService>(_ => mail)));
        var client = api.CreateClient();

        var timer = System.Diagnostics.Stopwatch.StartNew();
        var first = await client.PostAsync("/api/auth/forgot-password", Json.Body(new { email = $"{id}@sigao.test" }));
        timer.Stop();
        var second = await client.PostAsync("/api/auth/forgot-password", Json.Body(new { email = $"{id}@sigao.test" }));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode); // same answer: nothing tells the caller it was throttled
        Assert.True(timer.Elapsed < TimeSpan.FromSeconds(2), $"the answer waited for the mail server ({timer.Elapsed})");
        for (var i = 0; i < 100 && mail.Count == 0; i++) await Task.Delay(100);
        await Task.Delay(500);
        Assert.Equal(1, mail.Count);
    }

    // ---- A14-15 (Medium, CWE-348): the per-IP limit trusts X-Forwarded-For, which a client can set -----------------

    [Fact]
    public async Task Rotating_the_forwarded_address_does_not_escape_the_ceiling_on_sign_in_attempts()
    {
        using var limited = Api.WithWebHostBuilder(b => b.UseSetting("Security:AuthRateLimitGlobalPerMinute", "3"));
        var client = limited.CreateClient();
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
            {
                Content = Json.Body(new { email = $"{Unique("nobody")}@sigao.test", password = "Wrong-Passw0rd!" }),
            };
            request.Headers.Add("X-Forwarded-For", $"203.0.113.{i + 1}"); // a new "client" every time
            statuses.Add((await client.SendAsync(request)).StatusCode);
        }

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], statuses);
        // other endpoints are not counted
        Assert.NotEqual(HttpStatusCode.TooManyRequests, (await client.GetAsync("/api/auth/users/me")).StatusCode);
    }

    // ---- A14-06 (Medium, CWE-200): reference-check returned other directions' DAO titles --------------------------

    [Fact]
    public async Task Reference_check_gives_titles_only_within_scope()
    {
        var title = $"Titre confidentiel {Guid.NewGuid():N}";
        var reference = $"AO-A14-{Guid.NewGuid():N}"[..20];
        var id = await ProjectApi.Create(Api.ClientFor(Seed.St), title);
        await ProjectApi.Patch(Api.ClientFor(Seed.Admin), id, p => p["dao"]!["reference"] = reference);
        var url = $"/api/projects/reference-check?kind=dao&reference={Uri.EscapeDataString(reference)}";

        var outsider = await Json.Read(await Api.ClientFor(Seed.OtherSt).GetAsync(url));
        var insider = await Json.Read(await Api.ClientFor(Seed.St).GetAsync(url));

        Assert.False(outsider["available"]!.GetValue<bool>());
        Assert.DoesNotContain(title, outsider.ToJsonString());
        Assert.False(insider["available"]!.GetValue<bool>());
        Assert.Equal(title, insider["usedBy"]!.GetValue<string>());
    }

    // ---- A14-09 (Medium, CWE-639): a dossier could be filed in any direction, under any project master -----------

    [Theory]
    [InlineData(Seed.OtherSt)]   // direction B, the master is in A
    [InlineData(Seed.NoAccess)]  // an ST with no access rows at all
    public async Task A_dossier_cannot_be_filed_under_a_master_outside_the_callers_scope(string caller)
    {
        var title = $"Hors périmètre {Guid.NewGuid():N}";
        var client = Api.ClientFor(caller);

        var json = await client.PostAsync("/api/projects", Json.Body(ProjectApi.NewProject(title, caller, Seed.DirectionA, Seed.DivisionA, Seed.ProjectMaster)));
        var form = new MultipartFormDataContent { { new StringContent(JsonSerializer.Serialize(ProjectApi.NewProject(title, caller, Seed.DirectionA, Seed.DivisionA, Seed.ProjectMaster), Json.Web)), "ProjectData" } };
        var withDocuments = await client.PostAsync("/api/projects/with-documents", form);

        Assert.Equal(HttpStatusCode.Forbidden, json.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, withDocuments.StatusCode);
        Assert.False(Api.WithDb(db => db.Daos.Any(d => d.Title == title)));
    }

    [Fact]
    public async Task A_dossier_takes_its_direction_and_division_from_its_master()
    {
        // the client claims direction B; the master (pm-1) is in division A of direction A
        var created = await Json.Read(await Api.ClientFor(Seed.St).PostAsync("/api/projects",
            Json.Body(ProjectApi.NewProject($"Placé {Guid.NewGuid():N}", Seed.St, Seed.DirectionB, Seed.DivisionB, Seed.ProjectMaster))));
        var id = created["id"]!.GetValue<string>();

        var stored = Api.WithDb(db => db.Projects.AsNoTracking().Where(p => p.Id == id).Select(p => new { p.DirectionId, p.DivisionId }).Single());
        Assert.Equal(Seed.DirectionA, stored.DirectionId);
        Assert.Equal(Seed.DivisionA, stored.DivisionId);
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.St).GetAsync($"/api/projects/{id}")).StatusCode); // its creator sees it
        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.OtherSt).GetAsync($"/api/projects/{id}")).StatusCode);
    }

    [Fact]
    public async Task An_admin_still_files_a_dossier_where_it_says()
    {
        var id = await ProjectApi.Create(Api.ClientFor(Seed.Admin), $"Admin {Guid.NewGuid():N}", Seed.OtherSt, Seed.DirectionB, Seed.DivisionB);
        var stored = Api.WithDb(db => db.Projects.AsNoTracking().Where(p => p.Id == id).Select(p => new { p.DirectionId, p.InitiatorId }).Single());
        Assert.Equal(Seed.DirectionB, stored.DirectionId);
        Assert.Equal(Seed.OtherSt, stored.InitiatorId);
    }

    // ---- A14-13 (Medium, CWE-434): uploads were accepted on their extension alone --------------------------------

    private static MultipartFormDataContent Upload(string projectId, string fileName, byte[] bytes, string category = "Cps")
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return new MultipartFormDataContent
        {
            { file, "File", fileName },
            { new StringContent("Pièce A14-13"), "Name" },
            { new StringContent(category), "Category" },
            { new StringContent(projectId), "DaoId" },
        };
    }

    private static async Task<string?> ErrorCode(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync())?["error"]?["code"]?.GetValue<string>();

    [Theory]
    [InlineData("cps.pdf", "<html><script>alert(1)</script></html>")]  // a page renamed .pdf
    [InlineData("cps.docx", "MZ\u0090\u0000 executable")]             // a Windows executable renamed .docx
    [InlineData("rc.doc", "%PDF-1.4 a PDF renamed .doc")]
    [InlineData("notes.txt", "MZ\u0000\u0000binary")]                   // binary content in a text file
    public async Task An_upload_must_contain_what_its_extension_says(string fileName, string content)
    {
        var st = Api.ClientFor(Seed.St);
        var projectId = await ProjectApi.Create(st, $"Contenu {Guid.NewGuid():N}");

        var refused = await st.PostAsync("/api/documents/upload", Upload(projectId, fileName, System.Text.Encoding.Latin1.GetBytes(content)));

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal("INVALID_FILE_CONTENT", await ErrorCode(refused));
        Assert.False(Api.WithDb(db => db.Documents.Any(d => d.DocumentableId == projectId)));
    }

    [Fact]
    public async Task Genuine_files_are_still_accepted_and_a_replacement_is_checked_too()
    {
        var st = Api.ClientFor(Seed.St);
        var projectId = await ProjectApi.Create(st, $"Contenu {Guid.NewGuid():N}");

        foreach (var (name, bytes) in new[]
        {
            ("cps.pdf", "%PDF-1.7 cps"u8.ToArray()),
            ("rc.docx", "PK\u0003\u0004 rc"u8.ToArray()),
            ("bordereau.xls", new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1, 0x00 }),
            ("plan.png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00 }),
            ("notes.txt", "Notes de séance"u8.ToArray()),
        })
        {
            // « Autres documents »: the one piece that takes several files
            var accepted = await st.PostAsync("/api/documents/upload", Upload(projectId, name, bytes, "Autre"));
            Assert.True(accepted.StatusCode == HttpStatusCode.Created, $"{name}: {(int)accepted.StatusCode} {await accepted.Content.ReadAsStringAsync()}");
        }

        var documentId = Api.WithDb(db => db.Documents.First(d => d.DocumentableId == projectId && d.Name == "Pièce A14-13").Id);
        var page = new ByteArrayContent("<html>not a pdf</html>"u8.ToArray());
        var replaced = await st.PutAsync($"/api/documents/{documentId}/replace-file", new MultipartFormDataContent { { page, "File", "cps.pdf" } });
        Assert.Equal(HttpStatusCode.BadRequest, replaced.StatusCode);
    }

    // Opt-in (set SIGAO_AMSI_TEST=1): the antivirus logs a "threat found" alert for the EICAR test string on every
    // run. Needs Windows with an AMSI provider (Microsoft Defender by default).
    [Fact]
    public async Task With_virus_scanning_on_an_infected_upload_is_refused_and_a_clean_one_kept()
    {
        if (Environment.GetEnvironmentVariable("SIGAO_AMSI_TEST") != "1") return;
        using var scanning = Api.WithWebHostBuilder(b => b.UseSetting("DocumentManagement:EnableVirusScan", "true"));
        var st = scanning.CreateClient();
        st.DefaultRequestHeaders.Authorization = Api.ClientFor(Seed.St).DefaultRequestHeaders.Authorization;
        var projectId = await ProjectApi.Create(st, $"Antivirus {Guid.NewGuid():N}");
        // the EICAR test string, assembled at run time so the test assembly itself is not flagged on disk
        var eicar = string.Concat(@"X5O!P%@AP[4\PZX54(P^)7CC)7}", "$EICAR-STANDARD-ANTIVIRUS", "-TEST-FILE!$H+H*");

        var infected = await st.PostAsync("/api/documents/upload", Upload(projectId, "eicar.txt", System.Text.Encoding.ASCII.GetBytes(eicar)));
        var clean = await st.PostAsync("/api/documents/upload", Upload(projectId, "notes.txt", "Notes de séance"u8.ToArray()));

        Assert.Equal(HttpStatusCode.BadRequest, infected.StatusCode);
        Assert.Equal("MALWARE_DETECTED", await ErrorCode(infected));
        Assert.Equal(HttpStatusCode.Created, clean.StatusCode);
    }

    // ---- A14-07 (Medium, CWE-639): GET /api/directions/{id}/users listed any direction's members ------------------

    [Fact]
    public async Task Direction_members_are_listed_only_within_scope()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.OtherSt).GetAsync($"/api/directions/{Seed.DirectionA}/users")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.St).GetAsync($"/api/directions/{Seed.DirectionA}/users")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Api.ClientFor(Seed.Admin).GetAsync($"/api/directions/{Seed.DirectionA}/users")).StatusCode);
    }
}
