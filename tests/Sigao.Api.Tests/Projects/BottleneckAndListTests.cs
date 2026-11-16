using System.Net;
using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;
using sigao.api.Models;
using sigao.api.Services;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// Business-alignment plan, phases 5-7: the /daos filters on who holds a dossier and for how long, the « Délais et
/// goulets » report (GET projects/bottlenecks) and the one-time milestone guard.
/// </summary>
[Collection(ApiCollection.Name)]
public class BottleneckAndListTests(ApiFixture fixture)
{
    // ---- figures

    [Fact]
    public void Median_and_85th_percentile_are_the_stated_definitions()
    {
        Assert.Equal(3m, BottleneckService.Median([1, 3, 9]));
        Assert.Equal(4.5m, BottleneckService.Median([1, 3, 6, 9]));
        int[] ten = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
        Assert.Equal(9, BottleneckService.NearestRank(ten, 0.90)); // ceil(9.0) = 9th value
        Assert.Equal(10, BottleneckService.NearestRank([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11], 0.90)); // ceil(9.9) = 10th
        Assert.Equal(5, BottleneckService.NearestRank([5], 0.90));
    }

    // ---- one-time milestones

    [Fact]
    public void A_one_time_milestone_is_refused_the_second_time()
    {
        Assert.NotNull(WorkflowWriteGuard.DuplicateMilestone([("TENDER_PUBLISHED", null)], [("TENDER_PUBLISHED", null)]));
        Assert.NotNull(WorkflowWriteGuard.DuplicateMilestone([], [("DEFINITIVE_JUDGEMENT", null), ("DEFINITIVE_JUDGEMENT", null)]));
        // per market: the same step on another market is not a duplicate
        Assert.Null(WorkflowWriteGuard.DuplicateMilestone([("MARKET_SIGNED_HOLDER", "m1")], [("MARKET_SIGNED_HOLDER", "m2")]));
        Assert.NotNull(WorkflowWriteGuard.DuplicateMilestone([("MARKET_SIGNED_HOLDER", "m1")], [("MARKET_SIGNED_HOLDER", "m1")]));
        // repeatable actions are not concerned
        Assert.Null(WorkflowWriteGuard.DuplicateMilestone([("DAO_SUBMITTED_SM", null)], [("DAO_SUBMITTED_SM", null)]));
        Assert.Null(WorkflowWriteGuard.DuplicateMilestone([("TENDER_PUBLISHED", null)], [("TENDER_PUBLISHED_OVER_SB_RESERVE", null)]));
    }

    // ---- through the API

    private async Task Move(HttpClient client, string id, string stage, JsonArray history, Action<JsonObject>? change = null)
    {
        var body = await ProjectApi.Full(client, id);
        body["dao"]!["stage"] = stage;
        change?.Invoke(body);
        body["history"] = history;
        var response = await client.PatchAsync($"/api/projects/{id}", Json.Body(body));
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }

    private static Action<JsonObject> Remark(string text) => p => p["dao"]!["revisions"]!.AsArray().Add(new JsonObject
    {
        ["userId"] = Seed.Sm, ["from"] = "SM", ["comment"] = text, ["date"] = ApiFactory.Clock.GetUtcNow().UtcDateTime.ToString("o"), ["treated"] = false,
    });

    private async Task<string> ReturnedTwice(string name)
    {
        var st = fixture.Factory.ClientFor(Seed.St);
        var sm = fixture.Factory.ClientFor(Seed.Sm);
        var id = await ProjectApi.Create(st, name);
        for (var i = 1; i <= 2; i++)
        {
            await Move(st, id, "VALIDATION_SM", ProjectApi.History("DAO_SUBMITTED_SM", "VALIDATION_SM", Seed.St));
            await Move(sm, id, "ELABORATION", ProjectApi.History("DAO_RETURNED_TO_ST", "ELABORATION", Seed.Sm, details: $"Retour {i}"), Remark($"Retour {i}"));
        }
        await Move(st, id, "VALIDATION_SM", ProjectApi.History("DAO_SUBMITTED_SM", "VALIDATION_SM", Seed.St));
        return id;
    }

    private async Task<List<string>> Ids(string query)
    {
        var page = (JsonObject)await Json.Read(await fixture.Factory.ClientFor(Seed.Admin).GetAsync($"/api/projects/summary?pageSize=500&{query}"));
        return [.. page["items"]!.AsArray().Select(i => i!["id"]!.GetValue<string>())];
    }

    [Fact]
    public async Task The_list_filters_on_the_holder_the_wait_the_arrival_and_rework()
    {
        var id = await ReturnedTwice("Liste chez SM");
        var today = ProjectApi.Today;

        Assert.Contains(id, await Ids("holder=SM"));
        Assert.DoesNotContain(id, await Ids("holder=COMMISSION"));
        Assert.DoesNotContain(id, await Ids("holder=SM&wait=critical")); // arrived today
        Assert.DoesNotContain(id, await Ids("holder=SM&minDays=30"));
        Assert.Contains(id, await Ids($"arrivedFrom={today}&arrivedTo={today}"));
        Assert.DoesNotContain(id, await Ids("arrivedTo=2020-01-01"));
        Assert.Contains(id, await Ids("situation=rework"));
        Assert.Empty(await Ids("wait=nonsense"));

        var page = (JsonObject)await Json.Read(await fixture.Factory.ClientFor(Seed.Admin).GetAsync("/api/projects/summary?pageSize=500&sort=-arrivee"));
        var row = page["items"]!.AsArray().First(i => i!["id"]!.GetValue<string>() == id)!;
        Assert.Equal("DAO_SUBMITTED_SM", row["lastAction"]!["action"]!.GetValue<string>());
        Assert.Equal("ST", row["lastAction"]!["role"]!.GetValue<string>());
    }

    [Fact]
    public async Task The_bottleneck_report_measures_visits_backlog_and_returns_from_the_recorded_moves()
    {
        var id = await ReturnedTwice("Goulets mesurés");
        var response = await fixture.Factory.ClientFor(Seed.Admin).GetAsync("/api/projects/bottlenecks");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var report = (JsonObject)await Json.Read(response);

        var sm = report["backlog"]!.AsArray().First(b => b!["party"]!.GetValue<string>() == "SM")!;
        Assert.True(sm["dossiers"]!.GetValue<int>() >= 1);
        Assert.Equal(4, sm["buckets"]!.AsArray().Count);

        var stages = report["stageDurations"]!.AsArray();
        var validation = stages.First(s => s!["stage"]!.GetValue<string>() == "VALIDATION_SM")!;
        Assert.True(validation["completed"]!.GetValue<int>() >= 2); // the two visits ended by a return
        Assert.Equal("service", validation["holderKind"]!.GetValue<string>());

        var returns = report["returns"]!.AsArray();
        Assert.Contains(returns, r => r!["fromStage"]!.GetValue<string>() == "VALIDATION_SM" && r["reviewerRole"]!.GetValue<string>() == "SM");
        Assert.True(report["reworkedDossiers"]!.GetValue<int>() >= 1);
        Assert.Equal(5, report["minSample"]!.GetValue<int>());
        _ = id;
    }

    [Fact]
    public async Task The_bottleneck_report_is_for_the_administration_roles_only()
    {
        foreach (var user in new[] { Seed.Ce, Seed.Sm, Seed.St })
            Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Factory.ClientFor(user).GetAsync("/api/projects/bottlenecks")).StatusCode);

        var id = await ProjectApi.Create(fixture.Factory.ClientFor(Seed.St), "Goulets hors périmètre");
        // a Consultant of another direction does not see it; a FunctionalAdmin, with no access rows, sees every dossier
        var consultant = (JsonObject)await Json.Read(await fixture.Factory.ClientFor(AddUser("Consultant", Seed.DirectionB)).GetAsync("/api/projects/bottlenecks"));
        Assert.DoesNotContain(consultant["oldest"]!.AsArray(), o => o!["dossier"]!["projectId"]!.GetValue<string>() == id);
        var functional = await fixture.Factory.ClientFor(AddUser("FunctionalAdmin", null)).GetAsync("/api/projects/bottlenecks");
        Assert.Equal(HttpStatusCode.OK, functional.StatusCode);
        Assert.True(((JsonObject)await Json.Read(functional))["dossiers"]!.GetValue<int>() > 0);
    }

    private string AddUser(string role, string? directionId)
    {
        var id = $"user-goulets-{Guid.NewGuid():N}"[..24];
        fixture.Factory.WithDb(db =>
        {
            db.Users.Add(new User
            {
                Id = id, FullName = $"Goulets {role}", Email = $"{id}@sigao.test", Role = role, IsActive = true, PasswordHash = "x",
                DirectionId = directionId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            });
            if (directionId != null)
                db.UserProjectAccess.Add(new UserProjectAccess { Id = $"acc-{id}", UserId = id, DirectionId = directionId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
            return db.SaveChanges();
        });
        return id;
    }

    [Fact]
    public async Task A_second_publication_entry_is_refused_with_409()
    {
        var st = fixture.Factory.ClientFor(Seed.St);
        var sm = fixture.Factory.ClientFor(Seed.Sm);
        var id = await ProjectApi.Create(st, "Jalon unique");
        await Move(st, id, "VALIDATION_SM", ProjectApi.History("DAO_SUBMITTED_SM", "VALIDATION_SM", Seed.St));
        var body = await ProjectApi.Full(sm, id);
        var twice = ProjectApi.History("DAO_SIGNED_SM", "VALIDATION_SM", Seed.Sm);
        twice.Add(ProjectApi.History("DAO_SIGNED_SM", "VALIDATION_SM", Seed.Sm)[0]!.DeepClone());
        body["history"] = twice;
        var response = await sm.PatchAsync($"/api/projects/{id}", Json.Body(body));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("une fois", await response.Content.ReadAsStringAsync());
    }
}
