using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;
using sigao.api.DTOs;
using sigao.api.Utilities;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// GET /api/projects/dashboard-projects (perf/adr/0002 step 4) against GET /api/projects: for every viewer, the same
/// projects in the same order, and for each one the same values in every field the role dashboards read. The whole
/// shared database is compared, so the other tests' projects count too; this test adds the cases they lack
/// (revisions, markets with each contract flag, a history entry with an end date, a project out of A's scope).
/// The history is the full list's trimmed by Utilities/DashboardHistory.Keep (DashboardHistoryTests proves the trimmed
/// events give the dashboards the same answers).
/// </summary>
[Collection(ApiCollection.Name)]
public class DashboardProjectsTests(ApiFixture fixture)
{
    /// <summary>The fields of a project that the dashboards read, as the web reads them. Revisions are a count there,
    /// and neither list orders them, so they are compared as sorted ids.</summary>
    private static JsonObject Slim(JsonNode p)
    {
        JsonNode? F(JsonNode? o, string k) => o?[k]?.DeepClone();
        var dao = p["dao"]!;
        return new JsonObject
        {
            ["id"] = F(p, "id"),
            ["name"] = F(p, "name"),
            ["stage"] = F(p, "stage"),
            ["directionId"] = F(p, "directionId"),
            ["divisionId"] = F(p, "divisionId"),
            ["initiatorName"] = F(p, "initiatorName"),
            ["dao"] = new JsonObject
            {
                ["title"] = F(dao, "title"),
                ["stage"] = F(dao, "stage"),
                ["reference"] = F(dao, "reference"),
                ["expectedLaunchDate"] = F(dao, "expectedLaunchDate"),
                ["estimatedBudget"] = F(dao, "estimatedBudget"),
                ["lots"] = new JsonArray(dao["lots"]!.AsArray().Select(l => (JsonNode?)new JsonObject { ["id"] = F(l, "id") }).ToArray()),
                ["revisions"] = new JsonArray(dao["revisions"]!.AsArray().Select(r => r!["id"]!.GetValue<string>())
                    .Order(StringComparer.Ordinal).Select(id => (JsonNode?)new JsonObject { ["id"] = id }).ToArray()),
            },
            ["history"] = new JsonArray(p["history"]!.AsArray().Select(h => (JsonNode?)new JsonObject
            {
                ["timestamp"] = F(h, "timestamp"),
                ["action"] = F(h, "action"),
                ["stage"] = F(h, "stage"),
                ["actionDate"] = F(h, "actionDate"),
                ["endDate"] = F(h, "endDate"),
            }).ToArray()),
            ["markets"] = new JsonArray(p["markets"]!.AsArray().Select(m => (JsonNode?)new JsonObject
            {
                ["id"] = F(m, "id"),
                ["reference"] = F(m, "reference"),
                ["stage"] = F(m, "stage"),
                ["contract"] = new JsonObject
                {
                    ["signedByST"] = F(m!["contract"], "signedByST"),
                    ["signedByHolder"] = F(m["contract"], "signedByHolder"),
                    ["marketApproved"] = F(m["contract"], "marketApproved"),
                    ["budgetApproved"] = F(m["contract"], "budgetApproved"),
                    ["marketVisa"] = F(m["contract"], "marketVisa"),
                    ["approvalNotified"] = F(m["contract"], "approvalNotified"),
                    ["prestataireSigned"] = F(m["contract"], "prestataireSigned"),
                    ["finalGuaranteeUrl"] = F(m["contract"], "finalGuaranteeUrl"),
                },
            }).ToArray()),
        };
    }

    /// <summary>The full list's project with only the history events DashboardHistory.Keep keeps, in their order.</summary>
    private static JsonNode Trimmed(JsonNode p)
    {
        var copy = p.DeepClone();
        var events = copy["history"]!.AsArray();
        var dtos = events.Select(h => new DashboardHistoryDto
        {
            Action = h!["action"]!.GetValue<string>(),
            Stage = h["stage"]?.GetValue<string>() ?? string.Empty,
            ActionDate = h["actionDate"]!.GetValue<DateTime>(),
            Timestamp = h["timestamp"]!.GetValue<DateTime>(),
        }).ToList();
        var kept = DashboardHistory.Keep(dtos).ToHashSet();
        var keptNodes = events.Where((_, i) => kept.Contains(dtos[i])).Select(h => h!.DeepClone()).ToArray();
        copy["history"] = new JsonArray(keptNodes);
        return copy;
    }

    [Fact]
    public async Task Same_values_as_the_full_list_for_every_viewer()
    {
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        var st = fixture.Factory.ClientFor(Seed.St);

        // returned for revision twice, one of them treated
        var revised = await ProjectApi.Create(st, "Tableau de bord révisé");
        await ProjectApi.Patch(admin, revised, p =>
        {
            p["dao"]!["reference"] = "TB-01/2026";
            var revisions = p["dao"]!["revisions"]!.AsArray();
            revisions.Add(new JsonObject { ["userId"] = Seed.Sm, ["from"] = "SM", ["comment"] = "Compléter le CPS", ["date"] = "2026-04-15T10:00:00Z", ["treated"] = true });
            revisions.Add(new JsonObject { ["userId"] = Seed.Sm, ["from"] = "SM", ["comment"] = "Revoir l'estimation", ["date"] = "2026-04-16T10:00:00Z", ["treated"] = false });
        });

        // contracting, with one market per lot: every combination of the flags the SB and ST rules read
        var contracting = await ProjectApi.Create(st, "Tableau de bord contractualisation");
        await ProjectApi.Patch(admin, contracting, p =>
        {
            p["dao"]!["stage"] = "CONTRACTING";
            var lots = p["dao"]!["lots"]!.AsArray();
            var markets = new JsonArray();
            for (var i = 0; i < lots.Count; i++)
                markets.Add(new JsonObject
                {
                    ["id"] = "",
                    ["reference"] = $"M-TB{i + 1}/2026",
                    ["stage"] = "CONTRACTING",
                    ["lots"] = new JsonArray(new JsonObject { ["id"] = lots[i]!["id"]!.DeepClone() }),
                    ["contract"] = new JsonObject
                    {
                        ["content"] = "",
                        ["signedByST"] = true,
                        ["signedByHolder"] = true,
                        ["marketApproved"] = i == 0,
                        ["budgetApproved"] = i == 0 ? false : null,
                        // the SM's later contracting steps (task-inbox.ts reads them)
                        ["marketVisa"] = i == 1 ? true : null,
                        ["approvalNotified"] = i == 1 ? true : null,
                        ["prestataireSigned"] = i == 1 ? false : null,
                        ["finalGuaranteeUrl"] = i == 1 ? "garantie.pdf" : null,
                    },
                });
            p["markets"] = markets;
        });

        // a history entry with an end date (the lifecycle tracker reads it)
        var body = await ProjectApi.Full(admin, contracting);
        var entry = ProjectApi.History("DAO_SUBMITTED_TO_SM", "VALIDATION_SM", Seed.St);
        entry[0]!["endDate"] = ProjectApi.Today;
        body["history"] = entry;
        var patched = await admin.PatchAsync($"/api/projects/{contracting}", Json.Body(body));
        Assert.True(patched.IsSuccessStatusCode, await patched.Content.ReadAsStringAsync());

        // out of direction A's scope
        var inB = await ProjectApi.Create(fixture.Factory.ClientFor(Seed.Admin), "Tableau de bord B", Seed.OtherSt, Seed.DirectionB, Seed.DivisionB);

        foreach (var user in new[] { Seed.Admin, Seed.St, Seed.Sm, Seed.Ce, Seed.Sb, Seed.Sor, Seed.Tp, Seed.OtherSt, Seed.NoAccess })
        {
            var client = fixture.Factory.ClientFor(user);
            var listResponse = await client.GetAsync("/api/projects");
            var slimResponse = await client.GetAsync("/api/projects/dashboard-projects");
            Assert.Equal(listResponse.StatusCode, slimResponse.StatusCode);

            var list = (await Json.Read(listResponse)).AsArray();
            var slim = (await Json.Read(slimResponse)).AsArray();
            Assert.Equal(list.Select(p => p!["id"]!.GetValue<string>()), slim.Select(p => p!["id"]!.GetValue<string>()));
            for (var i = 0; i < list.Count; i++)
                Assert.Equal(Slim(Trimmed(list[i]!)).ToJsonString(), Slim(slim[i]!).ToJsonString());

            // nothing beyond those fields
            foreach (var p in slim)
                Assert.Equal(new[] { "dao", "directionId", "divisionId", "followUp", "history", "id", "initiatorName", "markets", "name", "stage" },
                    p!.AsObject().Select(kv => kv.Key).Order(StringComparer.Ordinal));

            var ids = slim.Select(p => p!["id"]!.GetValue<string>()).ToHashSet();
            // the scope is the list's (compared above); pin a few viewers so a wrong scope can't pass on both sides
            if (user is Seed.Admin) Assert.True(ids.Contains(revised) && ids.Contains(contracting) && ids.Contains(inB));
            if (user is Seed.St) Assert.True(ids.Contains(revised) && ids.Contains(contracting) && !ids.Contains(inB));
            if (user is Seed.OtherSt) Assert.True(!ids.Contains(revised) && ids.Contains(inB));
            if (user is Seed.NoAccess) Assert.Empty(ids);
        }

        // the cases this test adds really are in the comparison
        var all = (await Json.Read(await admin.GetAsync("/api/projects/dashboard-projects"))).AsArray();
        var r = all.Single(p => p!["id"]!.GetValue<string>() == revised)!;
        Assert.Equal(2, r["dao"]!["revisions"]!.AsArray().Count);
        var c = all.Single(p => p!["id"]!.GetValue<string>() == contracting)!;
        Assert.Equal(2, c["markets"]!.AsArray().Count);
        // the end date is in the full list (compared above through the trim) and survives it: first VALIDATION_SM event
        Assert.Contains((await Json.Read(await admin.GetAsync($"/api/projects/{contracting}"))).AsObject()["history"]!.AsArray(), h => h!["endDate"] != null);
        Assert.Contains(c["history"]!.AsArray(), h => h!["endDate"] != null);
        Assert.Equal(300000m, c["dao"]!["estimatedBudget"]!.GetValue<decimal>());
    }
}
