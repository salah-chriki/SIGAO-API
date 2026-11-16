using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sigao.Api.Tests.Infrastructure;
using Sigao.Api.Tests.Projects;
using sigao.api.Models;

namespace Sigao.Api.Tests.Security;

/// <summary>
/// Security audit, third round (2026-11-14, SIGAO-API/audit/REPORT-2026-11-14-R3.md). One test per finding: the
/// refusal and, next to it, the legitimate use that must keep working. Every test builds its own data.
/// </summary>
[Collection(ApiCollection.Name)]
public class SecurityAuditRoundThreeTests(ApiFixture fixture)
{
    private ApiFactory Api => fixture.Factory;

    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..(prefix.Length + 13)];

    private string AddUser(string role, string directionId, string password = "Old-Passw0rd!")
    {
        var id = Unique("user-r3");
        Api.WithDb(db =>
        {
            db.Users.Add(new User
            {
                Id = id, FullName = $"R3 {role}", Email = $"{id}@sigao.test", Role = role, IsActive = true,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password, 4), DirectionId = directionId,
                DivisionId = directionId == Seed.DirectionA ? Seed.DivisionA : Seed.DivisionB,
                PasswordLastChangedAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            });
            db.UserProjectAccess.Add(new UserProjectAccess { Id = $"acc-{id}", UserId = id, DirectionId = directionId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            return db.SaveChanges();
        });
        return id;
    }

    // ---- R3-02 (Medium): POST /api/notifications delivered any text to any account -----------------------------

    [Fact]
    public async Task A_notification_reaches_only_people_who_can_see_its_dossier()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "R3 notification target");
        var outsider = AddUser("SM", Seed.DirectionB); // no access to direction A's dossiers
        var message = $"Votre session expire, reconnectez-vous sur http://evil.example {Guid.NewGuid():N}";

        var toOutsider = await Api.ClientFor(Seed.St).PostAsync("/api/notifications",
            Json.Body(new { projectId, userId = outsider, message }));
        var toAdmin = await Api.ClientFor(Seed.St).PostAsync("/api/notifications",
            Json.Body(new { projectId, userId = Seed.Admin, message }));
        var unknownRole = await Api.ClientFor(Seed.St).PostAsync("/api/notifications",
            Json.Body(new { projectId, userRole = "Admin", message }));

        Assert.Equal(HttpStatusCode.Forbidden, toOutsider.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, toAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, unknownRole.StatusCode); // by role: only the role's members with access, as before
        Assert.False(Api.WithDb(db => db.Notifications.Any(n => n.Message == message && (n.UserId == outsider || n.UserId == Seed.Admin))),
            "a notification was delivered to someone outside the dossier");

        // the views' use: notify a role about a dossier in scope, and one named colleague who can see it
        var byRole = await Api.ClientFor(Seed.St).PostAsync("/api/notifications",
            Json.Body(new { projectId, userRole = "SM", message = "Dossier soumis" }));
        Assert.Equal(HttpStatusCode.OK, byRole.StatusCode);
        Assert.Contains(Seed.Sm, (await Json.Read(byRole)).AsArray().Select(n => n!["userId"]!.GetValue<string>()));
        var toColleague = await Api.ClientFor(Seed.St).PostAsync("/api/notifications",
            Json.Body(new { projectId, userId = Seed.Sm, message = "Dossier soumis" }));
        Assert.Equal(HttpStatusCode.OK, toColleague.StatusCode);
    }

    [Fact]
    public async Task A_notification_message_is_bounded()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "R3 notification size");
        var huge = await Api.ClientFor(Seed.St).PostAsync("/api/notifications",
            Json.Body(new { projectId, userRole = "SM", message = new string('x', 5000) }));
        Assert.Equal(HttpStatusCode.BadRequest, huge.StatusCode);
    }

    // ---- R3-07 (Low, hardening): the API accepts tokens signed with HS256 only ---------------------------------

    [Fact]
    public async Task A_token_signed_with_another_algorithm_is_refused()
    {
        var genuine = Api.ClientFor(Seed.Admin).DefaultRequestHeaders.Authorization!.Parameter!;
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler { MapInboundClaims = false };
        var parsed = handler.ReadJwtToken(genuine);
        var secret = Api.Services.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()["Jwt:SecretKey"]!;
        var key = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(secret));
        var resigned = handler.WriteToken(new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(
            new System.IdentityModel.Tokens.Jwt.JwtHeader(new Microsoft.IdentityModel.Tokens.SigningCredentials(key, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha512)),
            parsed.Payload));
        // same key, same claims: only the algorithm differs
        var client = Api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", resigned);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/validate")).StatusCode);

        var control = Api.CreateClient();
        control.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", genuine);
        Assert.Equal(HttpStatusCode.OK, (await control.GetAsync("/api/auth/validate")).StatusCode);
    }

    // ---- R3-08 (Low): validate-operation answered for any user id, telling which accounts are Admin ------------

    [Fact]
    public async Task Validate_operation_answers_for_the_caller_only()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "R3 validate-operation");
        var file = new ByteArrayContent("%PDF-1.4 r3"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        var upload = await Api.ClientFor(Seed.St).PostAsync("/api/documents/upload", new MultipartFormDataContent
        {
            { file, "File", "autre.pdf" }, { new StringContent("autre.pdf"), "Name" },
            { new StringContent("Autre"), "Category" }, { new StringContent(projectId), "DaoId" },
        });
        var documentId = ((JsonObject)await Json.Read(upload))["document"]!["id"]!.GetValue<string>();

        static async Task<string> Reason(HttpResponseMessage r) => (await Json.Read(r))["data"]!["reason"]?.GetValue<string>() ?? "";
        var aboutAdmin = await Api.ClientFor(Seed.St).PostAsync("/api/WorkflowPermission/validate-operation",
            Json.Body(new { documentId, userId = Seed.Admin, operation = 0 }));
        Assert.Equal(HttpStatusCode.OK, aboutAdmin.StatusCode);
        Assert.DoesNotContain("Admin", await Reason(aboutAdmin));

        // an Admin may still ask about another account
        var byAdmin = await Api.ClientFor(Seed.Admin).PostAsync("/api/WorkflowPermission/validate-operation",
            Json.Body(new { documentId, userId = Seed.Admin, operation = 0 }));
        Assert.Contains("Admin", await Reason(byAdmin));
    }

    // ---- R3-03 (Medium): change-password was an unlimited oracle for the current password -----------------------

    [Fact]
    public async Task Change_password_locks_after_repeated_wrong_current_passwords()
    {
        var userId = AddUser("ST", Seed.DirectionA, "Right-Passw0rd!");
        var client = Api.ClientFor(userId);

        for (var i = 0; i < 5; i++)
        {
            var wrong = await client.PostAsync("/api/auth/change-password",
                Json.Body(new { currentPassword = $"Wrong-Passw0rd!{i}", newPassword = "New-Passw0rd!9" }));
            Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        }

        // the sixth try has the right current password, but the account is now locked: refused, password unchanged
        var right = await client.PostAsync("/api/auth/change-password",
            Json.Body(new { currentPassword = "Right-Passw0rd!", newPassword = "New-Passw0rd!9" }));
        Assert.Equal(HttpStatusCode.BadRequest, right.StatusCode);
        var stored = Api.WithDb(db => db.Users.AsNoTracking().Single(u => u.Id == userId));
        Assert.True(BCrypt.Net.BCrypt.Verify("Right-Passw0rd!", stored.PasswordHash), "the password changed while the account was locked");
        Assert.NotNull(stored.LockedUntil);
    }

    [Fact]
    public async Task Change_password_still_works_and_clears_earlier_failures()
    {
        var userId = AddUser("ST", Seed.DirectionA, "Right-Passw0rd!");
        var client = Api.ClientFor(userId);
        var wrong = await client.PostAsync("/api/auth/change-password",
            Json.Body(new { currentPassword = "Wrong-Passw0rd!", newPassword = "New-Passw0rd!9" }));
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        var right = await client.PostAsync("/api/auth/change-password",
            Json.Body(new { currentPassword = "Right-Passw0rd!", newPassword = "New-Passw0rd!9" }));
        Assert.Equal(HttpStatusCode.OK, right.StatusCode);
        Assert.Equal(0, Api.WithDb(db => db.Users.AsNoTracking().Single(u => u.Id == userId).FailedLoginAttempts));
    }
}

/// <summary>R3-01: bulk document operations with the dossier v2 stage rules on (the default).</summary>
[Collection(DossierV2Collection.Name)]
public class SecurityAuditRoundThreeBulkTests(DossierV2Fixture fixture)
{
    private ApiFactory Api => fixture.Factory;

    private async Task<string> Upload(string userId, string projectId, string category)
    {
        var file = new ByteArrayContent("%PDF-1.4 dossier"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        var form = new MultipartFormDataContent
        {
            { file, "File", $"{category}.pdf" },
            { new StringContent($"{category}.pdf"), "Name" },
            { new StringContent(category), "Category" },
            { new StringContent(projectId), "DaoId" },
        };
        var response = await Api.ClientFor(userId).PostAsync("/api/documents/upload", form);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return ((JsonObject)await Json.Read(response))["document"]!["id"]!.GetValue<string>();
    }

    private async Task<HttpResponseMessage> MoveTo(string userId, string projectId, string stage)
    {
        var body = await ProjectApi.Full(Api.ClientFor(Seed.Admin), projectId);
        body["dao"]!["stage"] = stage;
        body["history"] = new JsonArray();
        return await Api.ClientFor(userId).PatchAsync($"/api/projects/{projectId}", Json.Body(body));
    }

    // ---- R3-01 (High): /api/documents/bulk ignored the stage lock and wrote no audit row --------------------------

    [Fact]
    public async Task Bulk_delete_and_update_respect_the_stage_lock()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "R3 bulk stage lock");
        var cps = await Upload(Seed.St, projectId, "Cps");
        await Upload(Seed.St, projectId, "AvisDeLAppelDOffre");
        await Upload(Seed.St, projectId, "Rc");
        await Upload(Seed.St, projectId, "NoteDePresentation");
        Assert.Equal(HttpStatusCode.NoContent, (await MoveTo(Seed.St, projectId, "VALIDATION_SM")).StatusCode);

        // the single endpoints refuse the ST at VALIDATION_SM: so must the bulk one
        var delete = await Api.ClientFor(Seed.St).PostAsync("/api/documents/bulk",
            Json.Body(new { operation = "delete", reason = "Pièces en double", documentIds = new[] { cps }, force = true }));
        var update = await Api.ClientFor(Seed.St).PostAsync("/api/documents/bulk",
            Json.Body(new { operation = "update", documentIds = new[] { cps }, updates = new { category = "Autre", description = "changed" } }));

        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        var stored = Api.WithDb(db => db.Documents.AsNoTracking().SingleOrDefault(d => d.Id == cps));
        Assert.NotNull(stored);
        Assert.Equal(DocumentCategory.Cps, stored!.Category);
    }

    [Fact]
    public async Task Bulk_delete_still_works_while_editable_and_is_audited()
    {
        var projectId = await ProjectApi.Create(Api.ClientFor(Seed.St), "R3 bulk audit");
        var first = await Upload(Seed.St, projectId, "Autre");
        var second = await Upload(Seed.St, projectId, "Autre");

        var response = await Api.ClientFor(Seed.St).PostAsync("/api/documents/bulk",
            Json.Body(new { operation = "delete", reason = "Pièces en double", documentIds = new[] { first, second }, force = true }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(Api.WithDb(db => db.Documents.Any(d => d.Id == first || d.Id == second)));
        var audited = Api.WithDb(db => db.AuditLogs.AsNoTracking()
            .Where(a => a.Operation == AuditOperations.DocumentDelete && (a.ResourceId == first || a.ResourceId == second))
            .Select(a => a.UserId).ToList());
        Assert.Equal(2, audited.Count);
        Assert.All(audited, u => Assert.Equal(Seed.St, u));
    }
}
