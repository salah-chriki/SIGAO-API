using System.Net;
using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;
using Sigao.Api.Tests.Projects;

namespace Sigao.Api.Tests.Security;

/// <summary>
/// The header bell's feed (perf/round-4): the latest of my-notifications with the counts of all of them, instead of the
/// bell downloading every notification ever received; and "mark all as read" as one UPDATE.
/// </summary>
[Collection(ApiCollection.Name)]
public class NotificationFeedTests(ApiFixture fixture)
{
    private ApiFactory Api => fixture.Factory;
    private static string Today => DateTime.UtcNow.ToString("yyyy-MM-dd");

    private async Task<string> SubmitToSm()
    {
        var id = await ProjectApi.Create(Api.ClientFor(Seed.St), $"Feed {Guid.NewGuid():N}");
        var body = await ProjectApi.Full(Api.ClientFor(Seed.Admin), id);
        body["dao"]!["stage"] = "VALIDATION_SM";
        body["history"] = ProjectApi.History("DAO_SUBMITTED_SM", "VALIDATION_SM", Seed.St, Today);
        Assert.Equal(HttpStatusCode.NoContent, (await Api.ClientFor(Seed.St).PatchAsync($"/api/projects/{id}", Json.Body(body))).StatusCode);
        return id;
    }

    private async Task<JsonArray> All() =>
        JsonNode.Parse(await Api.ClientFor(Seed.Sm).GetStringAsync("/api/notifications/my-notifications"))!.AsArray();

    private async Task<JsonObject> Feed(string query = "") =>
        JsonNode.Parse(await Api.ClientFor(Seed.Sm).GetStringAsync($"/api/notifications/my-notifications/feed{query}"))!.AsObject();

    [Fact]
    public async Task The_feed_is_the_latest_of_my_notifications_with_the_counts_of_all_of_them()
    {
        await SubmitToSm();
        await SubmitToSm();
        await SubmitToSm();

        var all = await All();
        var feed = await Feed("?limit=2");
        var items = feed["items"]!.AsArray();

        Assert.True(all.Count >= 3);
        Assert.Equal(2, items.Count);
        Assert.Equal(all.Count, (int)feed["total"]!);
        // unread, and still current: an « À vous » whose turn is over is not counted
        Assert.Equal(all.Count(n => !(bool)n!["isRead"]! && !(bool)n["turnPassed"]!), (int)feed["unreadCount"]!);
        // same notifications, same content (project name, stage...), same order as the head of the full list
        Assert.Equal(all.Take(2).Select(n => n!.ToJsonString()), items.Select(n => n!.ToJsonString()));

        // out-of-range limits are clamped (1–100)
        Assert.Single((await Feed("?limit=0"))["items"]!.AsArray());
    }

    [Fact]
    public async Task Mark_all_as_read_reads_them_all_at_once()
    {
        await SubmitToSm();
        Assert.True((int)(await Feed())["unreadCount"]! > 0);

        Assert.True((await Api.ClientFor(Seed.Sm).PutAsync("/api/notifications/my-notifications/mark-all-read", null)).IsSuccessStatusCode);

        Assert.Equal(0, (int)(await Feed())["unreadCount"]!);
        Assert.All(await All(), n => Assert.True((bool)n!["isRead"]!));
    }

    [Fact]
    public async Task A_turn_that_is_over_says_so_and_leaves_the_unread_count()
    {
        var id = await SubmitToSm();
        JsonNode Mine(JsonArray all) => all.Single(n => (string)n!["projectId"]! == id)!;
        var before = await Feed();
        var notification = Mine(await All());
        Assert.StartsWith("À vous", (string)notification["message"]!);
        Assert.False((bool)notification["turnPassed"]!);
        Assert.False((bool)notification["isRead"]!);

        // the SM sends it on to the CE: the SM's turn is over
        var body = await ProjectApi.Full(Api.ClientFor(Seed.Admin), id);
        body["dao"]!["stage"] = "VALIDATION_CE";
        body["history"] = ProjectApi.History("DAO_SENT_TO_CE", "VALIDATION_CE", Seed.Sm, Today);
        Assert.Equal(HttpStatusCode.NoContent, (await Api.ClientFor(Seed.Sm).PatchAsync($"/api/projects/{id}", Json.Body(body))).StatusCode);

        notification = Mine(await All());
        Assert.True((bool)notification["turnPassed"]!);
        Assert.False((bool)notification["isRead"]!); // still unread in the data: only no longer something to read
        Assert.Equal((int)before["unreadCount"]! - 1, (int)(await Feed())["unreadCount"]!);
    }
}
