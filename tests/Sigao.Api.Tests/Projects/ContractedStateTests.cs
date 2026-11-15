using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// « Contractualisé »: a dossier still at CONTRACTING whose markets have all had their ordre de service is the end of
/// SIGAO's circuit. Its follow-up says so (finished, contracted, the last OS date), nobody holds it, and its whole
/// treatment ends with that date; a market still in contracting keeps it open.
/// </summary>
[Collection(ApiCollection.Name)]
public class ContractedStateTests(ApiFixture fixture)
{
    private static JsonObject Market(JsonNode lot, string reference, string stage) => new()
    {
        ["id"] = "",
        ["reference"] = reference,
        ["stage"] = stage,
        ["lots"] = new JsonArray(new JsonObject { ["id"] = lot["id"]!.DeepClone() }),
        ["contract"] = new JsonObject { ["content"] = "", ["signedByST"] = true },
    };

    private async Task<string> ContractingWith(string name, params string[] marketStages)
    {
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        var id = await ProjectApi.Create(admin, name);
        await ProjectApi.Patch(admin, id, p =>
        {
            p["dao"]!["stage"] = "CONTRACTING";
            var lot = p["dao"]!["lots"]!.AsArray()[0]!;
            var markets = new JsonArray();
            for (var i = 0; i < marketStages.Length; i++)
                markets.Add(Market(lot, $"M-CS-{name.GetHashCode():x}-{i}/2026", marketStages[i]));
            p["markets"] = markets;
        });
        return id;
    }

    private async Task<JsonNode> FollowUp(string id) =>
        (await Json.Read(await fixture.Factory.ClientFor(Seed.Admin).GetAsync($"/api/projects/{id}/journey")))["followUp"]!;

    [Fact]
    public async Task Every_market_past_its_ordre_de_service_ends_the_circuit()
    {
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        var id = await ContractingWith("Contractualisé", "EXECUTION");
        var body = await ProjectApi.Full(admin, id);
        var marketId = body["markets"]!.AsArray()[0]!["id"]!.GetValue<string>();
        // ProjectApi.Patch sends no history: the ordre de service is recorded the way the SM's view does
        body["history"] = ProjectApi.History("SERVICE_ORDER_ISSUED", "EXECUTION", Seed.Sm, marketId: marketId);
        var patched = await admin.PatchAsync($"/api/projects/{id}", Json.Body(body));
        Assert.True(patched.IsSuccessStatusCode, await patched.Content.ReadAsStringAsync());

        var f = await FollowUp(id);
        Assert.True(f["contracted"]!.GetValue<bool>());
        Assert.True(f["finished"]!.GetValue<bool>());
        Assert.Empty(f["holders"]!.AsArray());
        Assert.StartsWith(ProjectApi.Today, f["contractedAt"]!.GetValue<string>());

        // the dashboards' and the inbox's lists say the same
        var row = (await Json.Read(await admin.GetAsync("/api/projects/dashboard-projects"))).AsArray()
            .Single(p => p!["id"]!.GetValue<string>() == id)!;
        Assert.True(row["followUp"]!["contracted"]!.GetValue<bool>());
    }

    [Fact]
    public async Task A_market_still_in_contracting_keeps_the_dossier_open()
    {
        var id = await ContractingWith("Contractualisation en cours", "EXECUTION", "CONTRACTING");
        var f = await FollowUp(id);
        Assert.False(f["contracted"]!.GetValue<bool>());
        Assert.False(f["finished"]!.GetValue<bool>());
        Assert.NotEmpty(f["holders"]!.AsArray());
    }

    [Fact]
    public async Task No_market_yet_is_not_contracted()
    {
        var id = await ContractingWith("Contractualisation sans marché");
        Assert.False((await FollowUp(id))["contracted"]!.GetValue<bool>());
    }
}
