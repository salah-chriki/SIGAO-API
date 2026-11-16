using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Projects;

/// <summary>Builds the requests the frontend sends, so tests read like the workflow.</summary>
public static class ProjectApi
{
    /// <summary>The body dao/new/page.tsx sends (createProjectBaseData + its history entry): no project name, no
    /// DAO budget (computed from the lots), a calendar launch date.</summary>
    public static object NewProject(string name, string initiator = Seed.St, string direction = Seed.DirectionA, string division = Seed.DivisionA, string master = Seed.ProjectMaster) => new
    {
        projectMasterId = master,
        initiatorId = initiator,
        divisionId = division,
        directionId = direction,
        dao = new
        {
            title = name,
            description = "Nettoyage et désinfection",
            stage = "ELABORATION",
            expectedLaunchDate = "2026-04-01",
            priority = "Moyenne",
            nature = "Travaux",
            passationMode = "AO",
            lots = new[]
            {
                new { lotNumber = "1", title = "Chambres froides A", description = "Bloc A", estimatedBudget = 200000 },
                new { lotNumber = "2", title = "Chambres froides B", description = "Bloc B", estimatedBudget = 100000 },
            },
        },
        history = new[]
        {
            new { timestamp = "2026-02-01T08:00:00Z", userId = initiator, details = "", action = "DAO_CREATED", stage = "ELABORATION" },
        },
    };

    public static async Task<string> Create(HttpClient client, string name, string initiator = Seed.St, string direction = Seed.DirectionA, string division = Seed.DivisionA, string master = Seed.ProjectMaster)
    {
        var created = await Json.Read(await client.PostAsync("/api/projects", Json.Body(NewProject(name, initiator, direction, division, master))));
        return created["id"]!.GetValue<string>();
    }

    public static async Task<JsonObject> Full(HttpClient client, string id) =>
        (JsonObject)await Json.Read(await client.GetAsync($"/api/projects/{id}/full"));

    /// <summary>GET the project, change it the way a view would and PATCH it back (history left empty: nothing new)</summary>
    public static async Task Patch(HttpClient client, string id, Action<JsonObject> change)
    {
        var body = await Full(client, id);
        change(body);
        body["history"] = new JsonArray();
        var response = await client.PatchAsync($"/api/projects/{id}", Json.Body(body));
        if ((int)response.StatusCode >= 300) throw new InvalidOperationException($"PATCH {id}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    /// <summary>
    /// Today's date, the default action date. The server stamps creation with its own clock and refuses an action
    /// dated before the latest one recorded (audit R16), so a fixed calendar date stops working once it is in the past.
    /// Snapshot turns dates within a day of the run into &lt;now&gt;. Read from the API's pinned clock.
    /// </summary>
    public static string Today => ApiFactory.Today.ToString("yyyy-MM-dd");

    /// <summary>One history entry, the way the views build it (they send only the new entries)</summary>
    public static JsonArray History(string action, string stage, string userId, string? actionDate = null, string? details = null, string? marketId = null)
    {
        var entry = new JsonObject
        {
            ["timestamp"] = ApiFactory.Clock.GetUtcNow().UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
            ["actionDate"] = actionDate ?? Today,
            ["userId"] = userId,
            ["action"] = action,
            ["stage"] = stage,
        };
        if (details != null) entry["details"] = details;
        if (marketId != null) entry["marketId"] = marketId;
        return new JsonArray(entry);
    }
}
