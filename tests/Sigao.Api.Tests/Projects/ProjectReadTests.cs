using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// Characterization of the project read endpoints (cleanup hotspots #4 ProjectService and #5 the Project
/// mapping): every shape the API returns for one freshly created project, per endpoint and per viewer.
/// Snapshots (*.verified.txt) are the current behavior; never re-accept them to make a refactoring pass.
/// </summary>
[Collection(ApiCollection.Name)]
public class ProjectReadTests(ApiFixture fixture)
{
    [Fact]
    public async Task Create_then_every_single_project_shape()
    {
        var st = fixture.Factory.ClientFor(Seed.St);
        var snap = new Snapshot();
        var create = await st.PostAsync("/api/projects", Json.Body(ProjectApi.NewProject("Lecture unique")));
        var created = await snap.Of(create);
        var id = (await Json.Read(await st.GetAsync(create.Headers.Location!))).AsObject()["id"]!.GetValue<string>();

        var result = new JsonObject
        {
            ["POST /api/projects"] = created,
            ["Location"] = create.Headers.Location?.AbsolutePath.Replace(id, snap.Id(id)),
        };
        foreach (var path in new[] { "{id}", "{id}/full", "{id}/details", "{id}/dao-detail", "{id}/access" })
            result[$"GET {path}"] = await snap.Of(await st.GetAsync($"/api/projects/{path.Replace("{id}", id)}"));
        await Verify(result.ToJsonString(Json.Web), "json");
    }

    [Fact]
    public async Task Lists_and_summaries_per_viewer()
    {
        var st = fixture.Factory.ClientFor(Seed.St);
        var inA = await ProjectApi.Create(st, "Liste A");
        var inB = await ProjectApi.Create(fixture.Factory.ClientFor(Seed.OtherSt), "Liste B", Seed.OtherSt, Seed.DirectionB, Seed.DivisionB);
        var snap = new Snapshot();
        snap.Id(inA); snap.Id(inB); // id_1 = project in direction A, id_2 = project in direction B
        var mine = new HashSet<string> { inA, inB };

        // Other tests add projects to the shared database: keep only this test's two, wherever the list puts them.
        JsonNode? onlyMine(JsonNode? body) => body switch
        {
            JsonArray a => new JsonArray(a.Where(p => p?["id"] is JsonValue v && mine.Contains(v.GetValue<string>())).Select(p => p!.DeepClone()).ToArray()),
            JsonObject o when o["items"] is JsonArray items => new JsonObject(o.Select(kv => KeyValuePair.Create(kv.Key, kv.Key == "items" ? onlyMine(items) : kv.Key == "total" ? JsonValue.Create("<depends on other tests>") : kv.Value?.DeepClone()))),
            _ => body?.DeepClone(),
        };

        var result = new JsonObject();
        foreach (var (who, user) in new[] { ("Admin", Seed.Admin), ("ST in A", Seed.St), ("SM in A", Seed.Sm), ("ST in B", Seed.OtherSt), ("no access rows", Seed.NoAccess) })
        {
            var client = fixture.Factory.ClientFor(user);
            var perUser = new JsonObject();
            foreach (var path in new[]
            {
                "", "summary", "summary?page=1&pageSize=50", "summary?search=Liste%20A", "summary?stage=ELABORATION", "summary/facets", "kpis",
                "my-projects", "stage/ELABORATION", $"initiator/{Seed.St}", $"projectmaster/{Seed.ProjectMaster}",
                "pending-action-projects", $"direction/{Seed.DirectionA}/dao-summary", "recent-history",
            })
            {
                var response = await client.GetAsync($"/api/projects/{path}".TrimEnd('/'));
                var aggregate = path is "summary/facets" or "process-overview" or "recent-history";
                var shot = await snap.Of(response, body => aggregate ? JsonValue.Create("<aggregates over the shared database>") : onlyMine(body));
                perUser[$"GET /api/projects/{path}".TrimEnd('/')] = shot;
            }
            result[who] = perUser;
        }
        await Verify(result.ToJsonString(Json.Web), "json");
    }

    [Fact]
    public async Task Unknown_and_out_of_scope_ids()
    {
        var snap = new Snapshot();
        var inB = await ProjectApi.Create(fixture.Factory.ClientFor(Seed.OtherSt), "Hors périmètre", Seed.OtherSt, Seed.DirectionB, Seed.DivisionB);
        snap.Id(inB);
        var st = fixture.Factory.ClientFor(Seed.St);
        var result = new JsonObject();
        foreach (var path in new[] { "{id}", "{id}/full", "{id}/details", "{id}/dao-detail" })
        {
            result[$"ST in A, project in B: GET {path}"] = await snap.Of(await st.GetAsync($"/api/projects/{path.Replace("{id}", inB)}"));
            result[$"unknown id: GET {path}"] = await snap.Of(await st.GetAsync($"/api/projects/{path.Replace("{id}", "does-not-exist")}"));
        }
        await Verify(result.ToJsonString(Json.Web), "json");
    }

    [Fact]
    public async Task Lots_and_bids_come_back_in_the_order_they_were_created_on_every_endpoint()
    {
        var st = fixture.Factory.ClientFor(Seed.St);
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        var body = JsonNode.Parse(Json.Body(ProjectApi.NewProject("Ordre")).ReadAsStringAsync().Result)!;
        body["dao"]!["lots"] = new JsonArray(Enumerable.Range(1, 12).Select(i => (JsonNode)new JsonObject
        {
            ["lotNumber"] = i.ToString(),
            ["title"] = $"Lot {i}",
            ["description"] = "",
            ["estimatedBudget"] = 1000 * i,
        }).ToArray());
        var id = (await Json.Read(await st.PostAsync("/api/projects", Json.Body(body))))["id"]!.GetValue<string>();
        await ProjectApi.Patch(admin, id, p =>
        {
            var bids = p["dao"]!["lots"]!.AsArray().Single(l => l!["lotNumber"]!.GetValue<string>() == "1")!["bids"]!.AsArray();
            foreach (var company in new[] { "Zed", "Alpha", "Mid", "Beta", "Omega" })
                bids.Add(new JsonObject { ["id"] = "", ["lotId"] = "", ["companyName"] = company, ["taxId"] = company, ["amount"] = 1, ["executionTimeframe"] = "1 Mois", ["submissionDate"] = "2026-03-01T00:00:00", ["observations"] = "" });
        });

        var expectedLots = Enumerable.Range(1, 12).Select(i => i.ToString()).ToArray();
        var expectedBids = new[] { "Zed", "Alpha", "Mid", "Beta", "Omega" };
        static JsonNode FirstLot(JsonNode project) => project["dao"]!["lots"]!.AsArray().First()!;
        var projects = new Dictionary<string, JsonNode>
        {
            ["GET /{id}"] = await Json.Read(await admin.GetAsync($"/api/projects/{id}")),
            ["GET /{id}/details"] = await Json.Read(await admin.GetAsync($"/api/projects/{id}/details")),
            ["GET /{id}/full"] = await Json.Read(await admin.GetAsync($"/api/projects/{id}/full")),
            ["GET /projects"] = (await Json.Read(await admin.GetAsync("/api/projects"))).AsArray().Single(p => p!["id"]!.GetValue<string>() == id)!,
        };
        foreach (var (endpoint, project) in projects)
        {
            Assert.True(expectedLots.SequenceEqual(project["dao"]!["lots"]!.AsArray().Select(l => l!["lotNumber"]!.GetValue<string>())), $"{endpoint}: lots out of order: {string.Join(",", project["dao"]!["lots"]!.AsArray().Select(l => l!["lotNumber"]!.GetValue<string>()))}");
            Assert.True(expectedBids.SequenceEqual(FirstLot(project)["bids"]!.AsArray().Select(b => b!["companyName"]!.GetValue<string>())), $"{endpoint}: bids out of order: {string.Join(",", FirstLot(project)["bids"]!.AsArray().Select(b => b!["companyName"]!.GetValue<string>()))}");
        }
    }
}
