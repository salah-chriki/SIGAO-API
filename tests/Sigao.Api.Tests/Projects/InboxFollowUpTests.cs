using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// One lateness model: the role dashboards' inbox (GET projects/dashboard-projects) and the supervision inbox (GET
/// projects/pending-action-projects) carry the same follow-up as the dossier page (GET projects/{id}/journey), so the
/// inbox's « Attente longue » / « Bloqué » is the level the dossier shows, in working days against the stage's
/// thresholds, and never a count of its own.
/// </summary>
[Collection(ApiCollection.Name)]
public class InboxFollowUpTests(ApiFixture fixture)
{
    [Theory]
    [InlineData("dashboard-projects")]
    [InlineData("pending-action-projects")]
    public async Task Inbox_rows_carry_the_dossier_page_follow_up(string endpoint)
    {
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        // one dossier waiting at a validation stage, so both lists hold at least one row with a holder
        var id = await ProjectApi.Create(admin, "Suivi boîte de réception", Seed.St, Seed.DirectionA, Seed.DivisionA);
        await ProjectApi.Patch(admin, id, p => p["dao"]!["stage"] = "VALIDATION_SM");

        var rows = (await Json.Read(await admin.GetAsync($"/api/projects/{endpoint}"))).AsArray();
        Assert.Contains(rows, r => r!["id"]!.GetValue<string>() == id);

        var compared = 0;
        // the planted dossier first, then a sample of the shared database's (each comparison is one journey request)
        foreach (var row in rows.OrderByDescending(r => r!["id"]!.GetValue<string>() == id).Take(12))
        {
            var rowId = row!["id"]!.GetValue<string>();
            var followUp = row["followUp"];
            Assert.NotNull(followUp);
            var journey = await Json.Read(await admin.GetAsync($"/api/projects/{rowId}/journey"));
            Assert.Equal(journey["followUp"]!.ToJsonString(), followUp!.ToJsonString());
            compared++;
        }
        Assert.True(compared > 0);

        var planted = rows.Single(r => r!["id"]!.GetValue<string>() == id)!["followUp"]!;
        var hold = Assert.Single(planted["holders"]!.AsArray());
        Assert.Equal("SM", hold!["party"]!.GetValue<string>());
        Assert.Equal("normal", planted["level"]!.GetValue<string>());
    }
}
