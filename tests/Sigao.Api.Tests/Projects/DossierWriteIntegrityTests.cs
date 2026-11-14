using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using sigao.api.Models;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// PATCH /api/projects/{id} under concurrency and repetition (production-readiness audit 2026-11-14). They cover
/// three defects found by reading the code: a stale copy overwrote the newer one, a request sent twice recorded
/// its decision twice, and a body echoing the history it had read stored that history again.
/// </summary>
[Collection(ApiCollection.Name)]
public class DossierWriteIntegrityTests(ApiFixture fixture)
{
    private ApiFactory Api => fixture.Factory;

    private static async Task<JsonObject> Body(HttpClient client, string id, Action<JsonObject> change, JsonArray? history = null)
    {
        var body = await ProjectApi.Full(client, id);
        change(body);
        body["history"] = history ?? new JsonArray();
        return body;
    }

    private int HistoryCount(string id, string? action = null) =>
        Api.WithDb(db => db.ProjectHistories.Count(h => h.ProjectId == id && (action == null || h.Action == action)));

    [Fact]
    public async Task The_dossier_carries_a_version_that_changes_with_every_write()
    {
        var st = Api.ClientFor(Seed.St);
        var id = await ProjectApi.Create(st, "Version du dossier");
        var first = (await ProjectApi.Full(st, id))["rowVersion"]!.GetValue<string>();
        Assert.False(string.IsNullOrEmpty(first));

        await ProjectApi.Patch(st, id, p => p["dao"]!["description"] = "Description revue");
        var second = (await ProjectApi.Full(st, id))["rowVersion"]!.GetValue<string>();
        Assert.NotEqual(first, second);
    }

    [Fact]
    public async Task A_write_made_from_an_older_copy_is_refused_and_changes_nothing()
    {
        var st = Api.ClientFor(Seed.St);
        var id = await ProjectApi.Create(st, "Deux onglets ouverts");

        // two copies of the same dossier, read before either is saved
        var first = await Body(st, id, p => p["dao"]!["description"] = "Saisie du premier onglet");
        var second = await Body(st, id, p => p["dao"]!["description"] = "Saisie du second onglet");

        Assert.Equal(HttpStatusCode.NoContent, (await st.PatchAsync($"/api/projects/{id}", Json.Body(first))).StatusCode);
        var stale = await st.PatchAsync($"/api/projects/{id}", Json.Body(second));

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var error = JsonNode.Parse(await stale.Content.ReadAsStringAsync())!["error"]!;
        Assert.Equal("STALE_DOSSIER", error["code"]!.GetValue<string>());
        Assert.Contains("modifié entre-temps", error["message"]!.GetValue<string>());
        Assert.Equal("Saisie du premier onglet", (await ProjectApi.Full(st, id))["dao"]!["description"]!.GetValue<string>());
    }

    [Fact]
    public async Task The_same_decision_sent_twice_is_recorded_once()
    {
        var st = Api.ClientFor(Seed.St);
        var id = await ProjectApi.Create(st, "Double clic sur Soumettre");
        var submit = await Body(st, id, p => p["dao"]!["stage"] = "VALIDATION_SM",
            ProjectApi.History("DAO_SUBMITTED_TO_SM", "VALIDATION_SM", Seed.St));
        var json = submit.ToJsonString();

        var once = await st.PatchAsync($"/api/projects/{id}", Json.Body(JsonNode.Parse(json)!));
        var twice = await st.PatchAsync($"/api/projects/{id}", Json.Body(JsonNode.Parse(json)!));

        Assert.Equal(HttpStatusCode.NoContent, once.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);
        Assert.Equal(1, HistoryCount(id, "DAO_SUBMITTED_TO_SM"));
    }

    [Fact]
    public async Task Concurrent_writes_of_the_same_copy_save_exactly_one()
    {
        var st = Api.ClientFor(Seed.St);
        var id = await ProjectApi.Create(st, "Écritures simultanées");
        var bodies = new List<string>();
        for (var i = 0; i < 6; i++)
            bodies.Add((await Body(st, id, p => p["dao"]!["description"] = $"Écriture {i}",
                ProjectApi.History("DAO_DRAFT_SAVED", "ELABORATION", Seed.St))).ToJsonString());
        var before = HistoryCount(id);

        var answers = await Task.WhenAll(bodies.Select(b => st.PatchAsync($"/api/projects/{id}", Json.Body(JsonNode.Parse(b)!))));

        Assert.Equal(1, answers.Count(a => a.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(5, answers.Count(a => a.StatusCode == HttpStatusCode.Conflict));
        // the five refused writes left nothing: not their text, not their history entry
        Assert.Equal(before + 1, HistoryCount(id));
    }

    [Fact]
    public async Task A_body_without_a_version_is_still_accepted()
    {
        var st = Api.ClientFor(Seed.St);
        var id = await ProjectApi.Create(st, "Client sans version");
        var body = await Body(st, id, p => { p.Remove("rowVersion"); p["dao"]!["description"] = "Sans version"; });

        Assert.Equal(HttpStatusCode.NoContent, (await st.PatchAsync($"/api/projects/{id}", Json.Body(body))).StatusCode);
    }

    [Fact]
    public async Task History_sent_back_as_it_was_read_is_not_stored_again()
    {
        var st = Api.ClientFor(Seed.St);
        var id = await ProjectApi.Create(st, "Historique renvoyé tel quel");
        await ProjectApi.Patch(st, id, p => p["dao"]!["description"] = "Premier enregistrement");
        var before = HistoryCount(id);
        Assert.True(before >= 1);

        // the legacy views send [...project.history, newEntry]: the entries already stored come back with their ids
        var body = await ProjectApi.Full(st, id);
        var echoed = (JsonArray)body["history"]!.DeepClone();
        echoed.Add(ProjectApi.History("DAO_DRAFT_SAVED", "ELABORATION", Seed.St)[0]!.DeepClone());
        body["history"] = echoed;

        Assert.Equal(HttpStatusCode.NoContent, (await st.PatchAsync($"/api/projects/{id}", Json.Body(body))).StatusCode);
        Assert.Equal(before + 1, HistoryCount(id));
    }

    [Fact]
    public async Task A_write_whose_history_entry_cannot_be_stored_changes_nothing()
    {
        var st = Api.ClientFor(Seed.St);
        var id = await ProjectApi.Create(st, "Historique refusé par la base");
        var before = HistoryCount(id);

        // the entry names a market that does not exist: the database refuses it (foreign key). Before the fix the
        // refusal was logged and swallowed, and the stage changed without any trace in the history.
        var response = await st.PatchAsync($"/api/projects/{id}", Json.Body(await Body(st, id,
            p => p["dao"]!["stage"] = "VALIDATION_SM",
            ProjectApi.History("DAO_SUBMITTED_TO_SM", "VALIDATION_SM", Seed.St, marketId: "no-such-market"))));

        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal("ELABORATION", (await ProjectApi.Full(st, id))["dao"]!["stage"]!.GetValue<string>());
        Assert.Equal(before, HistoryCount(id));
    }

    [Fact]
    public async Task A_write_updates_the_dossiers_modification_date()
    {
        var st = Api.ClientFor(Seed.St);
        var id = await ProjectApi.Create(st, "Date de modification");
        var created = Api.WithDb(db => db.Projects.Where(p => p.Id == id).Select(p => p.UpdatedAt).Single());
        await Task.Delay(20);

        await ProjectApi.Patch(st, id, p => p["dao"]!["description"] = "Modifié");

        Assert.True(Api.WithDb(db => db.Projects.Where(p => p.Id == id).Select(p => p.UpdatedAt).Single()) > created);
    }

    [Fact]
    public async Task Creating_the_markets_of_a_dossier_twice_does_not_replace_the_first_ones()
    {
        var id = await ProjectApi.Create(Api.ClientFor(Seed.St), "Marchés créés deux fois");
        // one awarded lot, as after the award step
        var lotId = Api.WithDb(db =>
        {
            var lot = db.Lots.First(l => l.Dao!.ProjectId == id);
            var bid = new Bid { LotId = lot.Id, CompanyName = "Entreprise A", TaxId = "001", Amount = 190000, SubmissionDate = DateTime.UtcNow };
            db.Bids.Add(bid);
            lot.AwardedBidId = bid.Id;
            db.SaveChanges();
            return lot.Id;
        });
        var sm = Api.ClientFor(Seed.Sm);

        var first = await sm.PostAsync($"/api/markets/project/{id}/create", null);
        var marketId = Api.WithDb(db => db.Lots.Single(l => l.Id == lotId).MarketId);
        var second = await sm.PostAsync($"/api/markets/project/{id}/create", null);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.NotNull(marketId);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        // the lot keeps its market: a repeated request (double click, retry) used to create another one and re-link the lot
        Assert.Equal(marketId, Api.WithDb(db => db.Lots.Single(l => l.Id == lotId).MarketId));
        Assert.Empty((await second.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).EnumerateArray());
    }
}
