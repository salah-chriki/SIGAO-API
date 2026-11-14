using System.Globalization;
using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// GET /api/projects/delay-report (/reports/delais, perf/adr/0002) against GET /api/projects: for every viewer, the
/// same projects in the same order, and for each one the values the delay report reads, derived from the full list the
/// way the page used to derive them (history entries whose action contains a milestone code, open markets with the sum
/// of their lots' awarded bids). This test adds a project with milestone history and an awarded, market-bound lot.
/// </summary>
[Collection(ApiCollection.Name)]
public class DelayReportTests(ApiFixture fixture)
{
    private static readonly string[] Codes =
    {
        "DAO_VALIDATED_CE", "BIDDING_CLOSED_OPENING_PLIS", "DEFINITIVE_JUDGEMENT", "MARKET_APPROVED_SM",
        "MARKET_VISA_SM", "APPROVAL_NOTIFIED_PROVIDER", "MARKET_HANDOVER_CONFIRMED", "SERVICE_ORDER_ISSUED",
    };

    private static JsonNode? F(JsonNode? o, string k) => o?[k]?.DeepClone();

    // decimals keep their scale in JSON (300000 vs 300000.00): compare the value
    private static string Amount(JsonNode? n) =>
        (n?.GetValue<decimal>() ?? 0m).ToString("0.##########", CultureInfo.InvariantCulture);

    private static JsonObject FromFullList(JsonNode p)
    {
        var dao = p["dao"]!;
        return new JsonObject
        {
            ["id"] = F(p, "id"),
            ["name"] = F(p, "name"),
            ["reference"] = F(dao, "reference"),
            ["directionId"] = F(p, "directionId"),
            ["divisionId"] = F(p, "divisionId"),
            ["expectedLaunchDate"] = F(dao, "expectedLaunchDate"),
            ["estimatedBudget"] = Amount(dao["estimatedBudget"]),
            ["lotCount"] = dao["lots"]!.AsArray().Count,
            ["history"] = new JsonArray(p["history"]!.AsArray()
                .Where(h => Codes.Any(c => h!["action"]!.GetValue<string>().Contains(c, StringComparison.Ordinal)))
                .Select(h => (JsonNode?)new JsonObject
                {
                    ["action"] = F(h, "action"),
                    ["timestamp"] = F(h, "timestamp"),
                    ["actionDate"] = F(h, "actionDate"),
                    ["marketId"] = F(h, "marketId"),
                }).ToArray()),
            ["markets"] = new JsonArray(p["markets"]!.AsArray()
                .Where(m => m!["stage"]!.GetValue<string>() != "CLOSED")
                .Select(m => (JsonNode?)new JsonObject
                {
                    ["id"] = F(m, "id"),
                    ["reference"] = F(m, "reference"),
                    ["stage"] = F(m, "stage"),
                    ["awardedAmount"] = Amount(m!["lots"]!.AsArray().Sum(l =>
                        l!["bids"]!.AsArray().Where(b => b!["id"]!.GetValue<string>() == l["awardedBidId"]?.GetValue<string>())
                            .Sum(b => b!["amount"]!.GetValue<decimal>()))),
                }).ToArray()),
        };
    }

    private static JsonObject FromReport(JsonNode r) => new()
    {
        ["id"] = F(r, "id"),
        ["name"] = F(r, "name"),
        ["reference"] = F(r, "reference"),
        ["directionId"] = F(r, "directionId"),
        ["divisionId"] = F(r, "divisionId"),
        ["expectedLaunchDate"] = F(r, "expectedLaunchDate"),
        ["estimatedBudget"] = Amount(r["estimatedBudget"]),
        ["lotCount"] = F(r, "lotCount"),
        ["history"] = F(r, "history"),
        ["markets"] = new JsonArray(r["markets"]!.AsArray().Select(m => (JsonNode?)new JsonObject
        {
            ["id"] = F(m, "id"),
            ["reference"] = F(m, "reference"),
            ["stage"] = F(m, "stage"),
            ["awardedAmount"] = Amount(m!["awardedAmount"]),
        }).ToArray()),
    };

    [Fact]
    public async Task Same_values_as_the_full_list_for_every_viewer()
    {
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        var st = fixture.Factory.ClientFor(Seed.St);

        // a dossier in contracting: CE validation, bids on lot 1, lot 1 awarded and in a market, market milestones
        var id = await ProjectApi.Create(st, "Rapport des délais");
        await ProjectApi.Patch(admin, id, p =>
        {
            var lot = p["dao"]!["lots"]![0]!;
            lot["bids"]!.AsArray().Add(new JsonObject { ["id"] = "", ["lotId"] = "", ["companyName"] = "Alpha", ["taxId"] = "001", ["amount"] = 180000.5, ["executionTimeframe"] = "1 Mois", ["submissionDate"] = "2026-03-01T00:00:00", ["observations"] = "" });
            lot["bids"]!.AsArray().Add(new JsonObject { ["id"] = "", ["lotId"] = "", ["companyName"] = "Beta", ["taxId"] = "002", ["amount"] = 190000, ["executionTimeframe"] = "1 Mois", ["submissionDate"] = "2026-03-01T00:00:00", ["observations"] = "" });
        });
        await ProjectApi.Patch(admin, id, p =>
        {
            p["dao"]!["stage"] = "CONTRACTING";
            var lot = p["dao"]!["lots"]![0]!;
            lot["awardedBidId"] = lot["bids"]!.AsArray().Single(b => b!["companyName"]!.GetValue<string>() == "Alpha")!["id"]!.DeepClone();
            p["markets"] = new JsonArray(new JsonObject
            {
                ["id"] = "",
                ["reference"] = "M-DELAIS/2026",
                ["stage"] = "CONTRACTING",
                ["lots"] = new JsonArray(new JsonObject { ["id"] = lot["id"]!.DeepClone() }),
                ["contract"] = new JsonObject { ["content"] = "", ["signedByST"] = true },
            });
        });
        var body = await ProjectApi.Full(admin, id);
        var marketId = body["markets"]![0]!["id"]!.GetValue<string>();
        var history = new JsonArray(
            ProjectApi.History("DAO_VALIDATED_CE", "TENDERING", Seed.Ce)[0]!.DeepClone(),
            ProjectApi.History("BIDDING_CLOSED_OPENING_PLIS", "EVALUATION", Seed.Sm)[0]!.DeepClone(),
            ProjectApi.History("MARKET_APPROVED_SM", "CONTRACTING", Seed.Sm, marketId: marketId)[0]!.DeepClone(),
            // not a milestone: left out of the report
            ProjectApi.History("DAO_SUBMITTED_TO_SM", "VALIDATION_SM", Seed.St)[0]!.DeepClone());
        body["history"] = history;
        var patched = await admin.PatchAsync($"/api/projects/{id}", Json.Body(body));
        Assert.True(patched.IsSuccessStatusCode, await patched.Content.ReadAsStringAsync());

        var inB = await ProjectApi.Create(fixture.Factory.ClientFor(Seed.Admin), "Rapport des délais B", Seed.OtherSt, Seed.DirectionB, Seed.DivisionB);

        foreach (var user in new[] { Seed.Admin, Seed.St, Seed.Sm, Seed.Ce, Seed.Sb, Seed.Sor, Seed.Tp, Seed.OtherSt, Seed.NoAccess })
        {
            var client = fixture.Factory.ClientFor(user);
            var listResponse = await client.GetAsync("/api/projects");
            var reportResponse = await client.GetAsync("/api/projects/delay-report");
            Assert.Equal(listResponse.StatusCode, reportResponse.StatusCode);

            var list = (await Json.Read(listResponse)).AsArray();
            var report = (await Json.Read(reportResponse)).AsArray();
            Assert.Equal(list.Select(p => p!["id"]!.GetValue<string>()), report.Select(r => r!["id"]!.GetValue<string>()));
            for (var i = 0; i < list.Count; i++)
                Assert.Equal(FromFullList(list[i]!).ToJsonString(), FromReport(report[i]!).ToJsonString());

            var ids = report.Select(r => r!["id"]!.GetValue<string>()).ToHashSet();
            if (user is Seed.St) Assert.True(ids.Contains(id) && !ids.Contains(inB));
            if (user is Seed.OtherSt) Assert.True(!ids.Contains(id) && ids.Contains(inB));
            if (user is Seed.NoAccess) Assert.Empty(ids);
        }

        // the cases this test adds really are in the comparison
        var row = (await Json.Read(await admin.GetAsync("/api/projects/delay-report"))).AsArray()
            .Single(r => r!["id"]!.GetValue<string>() == id)!;
        Assert.Equal(3, row["history"]!.AsArray().Count);
        Assert.Equal(marketId, row["markets"]![0]!["id"]!.GetValue<string>());
        Assert.Equal(180000.5m, row["markets"]![0]!["awardedAmount"]!.GetValue<decimal>());
        Assert.Equal(2, row["lotCount"]!.GetValue<int>());
    }
}
