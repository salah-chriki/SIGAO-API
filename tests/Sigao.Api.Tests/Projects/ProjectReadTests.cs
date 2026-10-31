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
        // id_1 = project in direction A, id_2 = project in direction B; bodies are filtered after normalization
        var mine = new HashSet<string> { snap.Id(inA), snap.Id(inB) };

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
                var shot = await snap.Of(response);
                shot["body"] = path is "summary/facets" or "process-overview" or "recent-history" ? JsonValue.Create("<aggregates over the shared database>") : onlyMine(shot["body"]);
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
}
