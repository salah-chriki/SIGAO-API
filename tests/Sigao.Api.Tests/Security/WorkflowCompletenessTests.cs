using System.Net;
using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;
using Sigao.Api.Tests.Projects;
using sigao.api.Models;

namespace Sigao.Api.Tests.Security;

/// <summary>
/// Functional audit 2026-11-13 (SIGAO-3/docs/FUNCTIONAL-AUDIT-2026-11-13.md): stage moves (role × from → to and their
/// preconditions), what a creation may set, the user-manager role, the audit journal and server-side notifications.
/// Every test builds its own data.
/// </summary>
[Collection(ApiCollection.Name)]
public class WorkflowCompletenessTests(ApiFixture fixture)
{
    private ApiFactory Api => fixture.Factory;
    private static string Today => DateTime.UtcNow.ToString("yyyy-MM-dd");

    private async Task<HttpResponseMessage> Patch(string user, string projectId, Action<JsonObject> change, JsonArray? history = null)
    {
        var body = await ProjectApi.Full(Api.ClientFor(Seed.Admin), projectId);
        change(body);
        body["history"] = history ?? new JsonArray();
        return await Api.ClientFor(user).PatchAsync($"/api/projects/{projectId}", Json.Body(body));
    }

    private string StageOf(string projectId) => Api.WithDb(db => db.Daos.Single(d => d.ProjectId == projectId).Stage);

    private async Task<string> AtStage(string stage)
    {
        var id = await ProjectApi.Create(Api.ClientFor(Seed.St), $"FA {stage} {Guid.NewGuid():N}");
        if (stage != "ELABORATION")
            Assert.Equal(HttpStatusCode.NoContent, (await Patch(Seed.Admin, id, p => p["dao"]!["stage"] = stage)).StatusCode);
        return id;
    }

    // #1: a role may only make its own moves, from the stage it acts on
    [Theory]
    [InlineData("ELABORATION", Seed.Sm, "TENDERING")]       // skipping CE and SB
    [InlineData("VALIDATION_SM", Seed.Sm, "CONTRACTING")]
    [InlineData("CONTRACTING", Seed.Ce, "VALIDATION_SM")]    // the CE's return, from the wrong stage
    [InlineData("TENDERING", Seed.St, "VALIDATION_SM")]      // the ST's submission, from the wrong stage
    [InlineData("VALIDATION_CE", Seed.Sb, "READY_FOR_PUBLICATION")]
    public async Task A_role_cannot_jump_stages(string from, string user, string to)
    {
        var id = await AtStage(from);
        var response = await Patch(user, id, p => p["dao"]!["stage"] = to, ProjectApi.History("JUMP", to, user, Today, details: "tentative"));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(from, StageOf(id));
    }

    // #2: the tender opens once the DAO is signed and published
    [Fact]
    public async Task Opening_the_tender_needs_signature_and_publication()
    {
        var id = await AtStage("READY_FOR_PUBLICATION");
        var refused = await Patch(Seed.Sm, id, p => { p["dao"]!["commissionTransmission"] = true; p["dao"]!["stage"] = "TENDERING"; });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("WORKFLOW_PRECONDITION", await refused.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.NoContent, (await Patch(Seed.Sm, id, p => { p["dao"]!["daoSigned"] = true; p["dao"]!["isPublished"] = true; })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Patch(Seed.Sm, id, p => { p["dao"]!["commissionTransmission"] = true; p["dao"]!["stage"] = "TENDERING"; })).StatusCode);
        Assert.Equal("TENDERING", StageOf(id));
    }

    // #3: contracting needs an awarded lot
    [Fact]
    public async Task Contracting_needs_an_awarded_lot()
    {
        var id = await AtStage("AWARDING");
        Assert.Equal(HttpStatusCode.Conflict, (await Patch(Seed.Sm, id, p => p["dao"]!["stage"] = "CONTRACTING")).StatusCode);
        Assert.Equal("AWARDING", StageOf(id));
    }

    // #4: a return for correction carries its reason
    [Fact]
    public async Task A_return_needs_a_remark()
    {
        var id = await AtStage("VALIDATION_SM");
        Assert.Equal(HttpStatusCode.Conflict, (await Patch(Seed.Sm, id, p => p["dao"]!["stage"] = "ELABORATION",
            ProjectApi.History("DAO_RETURNED_TO_ST", "ELABORATION", Seed.Sm, Today))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Patch(Seed.Sm, id, p =>
        {
            p["dao"]!["stage"] = "ELABORATION";
            p["dao"]!["revisions"]!.AsArray().Add(new JsonObject { ["userId"] = Seed.Sm, ["from"] = "SM", ["comment"] = "Compléter le CPS", ["date"] = $"{Today}T10:00:00Z", ["treated"] = false });
        }, ProjectApi.History("DAO_RETURNED_TO_ST", "ELABORATION", Seed.Sm, Today, details: "Compléter le CPS"))).StatusCode);
    }

    // #5: an award names a bid of its own lot
    [Fact]
    public async Task An_award_must_name_a_bid_of_the_lot()
    {
        var id = await AtStage("AWARDING");
        var response = await Patch(Seed.Sm, id, p => p["dao"]!["lots"]![0]!["awardedBidId"] = "not-a-bid");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // #6: who creates, as whom, in which state
    [Theory]
    [InlineData(Seed.Ce)]
    [InlineData(Seed.Sb)]
    [InlineData(Seed.Tp)]
    public async Task Only_ST_SM_and_Admin_create_DAOs(string user)
    {
        var response = await Api.ClientFor(user).PostAsync("/api/projects", Json.Body(ProjectApi.NewProject("Refusée", user, Seed.DirectionA, Seed.DivisionA, Seed.ProjectMaster)));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_creation_is_a_draft_of_its_creator()
    {
        var body = JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(
            ProjectApi.NewProject("Création forcée", Seed.Sm, Seed.DirectionA, Seed.DivisionA, Seed.ProjectMaster), Json.Web))!.AsObject();
        body["dao"]!["stage"] = "CONTRACTING";
        body["dao"]!["isPublished"] = true;
        body["dao"]!["daoSigned"] = true;
        var created = await Json.Read(await Api.ClientFor(Seed.St).PostAsync("/api/projects", Json.Body(body)));
        var id = created["id"]!.GetValue<string>();

        var (stage, published, signed, initiator) = Api.WithDb(db =>
        {
            var dao = db.Daos.Single(d => d.ProjectId == id);
            return (dao.Stage, dao.IsPublished, dao.DaoSigned, db.Projects.Single(p => p.Id == id).InitiatorId);
        });
        Assert.Equal("ELABORATION", stage);
        Assert.Null(published);
        Assert.Null(signed);
        Assert.Equal(Seed.St, initiator);
    }

    // #11: the server tells whoever has a new step; the actor is not told
    [Fact]
    public async Task A_submission_notifies_the_SM_not_the_ST()
    {
        var id = await AtStage("ELABORATION");
        Assert.Equal(HttpStatusCode.NoContent, (await Patch(Seed.St, id, p => p["dao"]!["stage"] = "VALIDATION_SM",
            ProjectApi.History("DAO_SUBMITTED_SM", "VALIDATION_SM", Seed.St, Today))).StatusCode);

        var notified = Api.WithDb(db => db.Notifications.Where(n => n.ProjectId == id).Select(n => new { n.UserId, n.Message, n.ActorId }).ToList());
        var toSm = Assert.Single(notified, n => n.UserId == Seed.Sm);
        Assert.StartsWith("À vous : Examiner le DAO", toSm.Message);
        Assert.Equal(Seed.St, toSm.ActorId);
        Assert.DoesNotContain(notified, n => n.UserId == Seed.St);

        // the SM sends it to the CE: the CE is told, the SM is not told again
        Assert.Equal(HttpStatusCode.NoContent, (await Patch(Seed.Sm, id, p => p["dao"]!["stage"] = "VALIDATION_CE",
            ProjectApi.History("DAO_SENT_TO_CE", "VALIDATION_CE", Seed.Sm, Today))).StatusCode);
        var after = Api.WithDb(db => db.Notifications.Where(n => n.ProjectId == id).Select(n => n.UserId).ToList());
        Assert.Contains(Seed.Ce, after);
        Assert.Single(after, u => u == Seed.Sm);
    }

    // G3: my-notifications says whether the dossier moved on since a notification, and where it is now
    [Fact]
    public async Task A_notification_says_when_its_dossier_has_moved_on()
    {
        var id = await AtStage("ELABORATION");
        Assert.Equal(HttpStatusCode.NoContent, (await Patch(Seed.St, id, p => p["dao"]!["stage"] = "VALIDATION_SM",
            ProjectApi.History("DAO_SUBMITTED_SM", "VALIDATION_SM", Seed.St, Today))).StatusCode);

        async Task<JsonNode> SmNotification()
        {
            var list = JsonNode.Parse(await Api.ClientFor(Seed.Sm).GetStringAsync("/api/notifications/my-notifications"))!.AsArray();
            return list.Single(n => (string?)n!["projectId"] == id)!;
        }

        var fresh = await SmNotification();
        Assert.False((bool)fresh["projectChangedSince"]!);
        Assert.Equal("VALIDATION_SM", (string?)fresh["projectStage"]);
        Assert.False(string.IsNullOrEmpty((string?)fresh["projectName"]));

        // the SM acts on it: the notification it received is no longer current
        Assert.Equal(HttpStatusCode.NoContent, (await Patch(Seed.Sm, id, p => p["dao"]!["stage"] = "VALIDATION_CE",
            ProjectApi.History("DAO_SENT_TO_CE", "VALIDATION_CE", Seed.Sm, Today))).StatusCode);
        var moved = await SmNotification();
        Assert.True((bool)moved["projectChangedSince"]!);
        Assert.Equal("VALIDATION_CE", (string?)moved["projectStage"]);
    }

    private string AddFunctionalAdmin()
    {
        var id = $"user-fa-{Guid.NewGuid():N}"[..20];
        Api.WithDb(db =>
        {
            db.Users.Add(new User { Id = id, FullName = "Gestionnaire comptes", Email = $"{id}@sigao.test", PasswordHash = "x", Role = "FunctionalAdmin", IsActive = true });
            return db.SaveChanges();
        });
        return id;
    }

    private static object NewUser(string role, IEnumerable<string>? permissions = null) => new
    {
        email = $"new-{Guid.NewGuid():N}@sigao.test",
        password = "Motdepasse#2026",
        fullName = "Nouvel utilisateur",
        role,
        directionId = Seed.DirectionA,
        divisionId = Seed.DivisionA,
        permissions = permissions ?? Array.Empty<string>(),
        projectAccesses = new[] { new { directionId = Seed.DirectionA } },
    };

    // #8: FunctionalAdmin manages accounts, within limits; other roles don't
    [Fact]
    public async Task The_user_manager_role_works_within_its_limits()
    {
        var manager = Api.ClientFor(AddFunctionalAdmin());

        var created = await manager.PostAsync("/api/users", Json.Body(NewUser("ST")));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var createdId = (await Json.Read(created))["id"]!.GetValue<string>();

        Assert.Equal(HttpStatusCode.Forbidden, (await manager.PostAsync("/api/users", Json.Body(NewUser("Admin")))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.PostAsync("/api/users", Json.Body(NewUser("ST", new[] { Permissions.ManageUsers })))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.DeleteAsync($"/api/users/{Seed.Admin}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await manager.GetAsync("/api/users")).StatusCode);

        // an ST manages nobody
        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.St).PostAsync("/api/users", Json.Body(NewUser("ST")))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.St).DeleteAsync($"/api/users/{createdId}")).StatusCode);

        // #9: the creation is in the journal, which only an Admin reads
        Assert.True(Api.WithDb(db => db.AuditLogs.Any(a => a.Operation == "User.Create" && a.ResourceId == createdId)));
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync("/api/audit-logs")).StatusCode);
        var journal = await Json.Read(await Api.ClientFor(Seed.Admin).GetAsync($"/api/audit-logs?operation=User.Create&search={createdId}"));
        Assert.Equal(1, journal["total"]!.GetValue<int>());
    }

    // #17: a direction or division still in use is not deleted (it used to orphan dossiers and users)
    [Fact]
    public async Task Organisation_in_use_is_not_deleted()
    {
        var admin = Api.ClientFor(Seed.Admin);
        var refused = await admin.DeleteAsync($"/api/directions/{Seed.DirectionA}");
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("encore utilisée", await refused.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.DeleteAsync($"/api/divisions/{Seed.DivisionA}")).StatusCode);

        // an unused one goes
        var created = await Json.Read(await admin.PostAsync("/api/directions", Json.Body(new { name = "Direction vide", abbreviation = $"DV{Guid.NewGuid():N}"[..8] })));
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/directions/{created["id"]!.GetValue<string>()}")).StatusCode);
    }

    // #7: markets are created by the SM
    [Fact]
    public async Task Only_the_SM_creates_markets()
    {
        var id = await AtStage("AWARDING");
        Assert.Equal(HttpStatusCode.Forbidden, (await Api.ClientFor(Seed.St).PostAsync($"/api/markets/project/{id}/create", null)).StatusCode);
    }
}
