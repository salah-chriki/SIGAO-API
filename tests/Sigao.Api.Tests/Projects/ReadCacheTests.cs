using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// Services/ReadCache.cs and FollowUpCache.cs keep the /daos rows and the follow-ups until a write: what a write
/// changes is in the very next read, for the writer and for everyone else.
/// </summary>
[Collection(ApiCollection.Name)]
public class ReadCacheTests(ApiFixture fixture)
{
    private static async Task<JsonObject> Summary(HttpClient client, string query) =>
        (await Json.Read(await client.GetAsync($"/api/projects/summary?{query}"))).AsObject();

    [Fact]
    public async Task A_write_is_in_the_next_list_read()
    {
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        var otherSt = fixture.Factory.ClientFor(Seed.OtherSt);
        var before = (await Summary(admin, "pageSize=0"))["total"]!.GetValue<int>();
        await Summary(otherSt, "pageSize=0&sort=attente"); // computed and kept

        var id = await ProjectApi.Create(admin, "Cache lecture", initiator: Seed.OtherSt, direction: Seed.DirectionB, division: Seed.DivisionB);
        Assert.Equal(before + 1, (await Summary(admin, "pageSize=0"))["total"]!.GetValue<int>());

        await ProjectApi.Patch(admin, id, p => p["dao"]!["stage"] = "EXAMEN_SM");
        var row = (await Summary(otherSt, "pageSize=0&sort=attente"))["items"]!.AsArray()
            .Single(r => r!["id"]!.GetValue<string>() == id)!;
        Assert.Equal("EXAMEN_SM", row["stage"]!.GetValue<string>());
        Assert.Contains("SM", row["waitingOn"]!.AsArray().Select(r => r!.GetValue<string>()));
    }
}
