using System.Net;
using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;
using sigao.api.Utilities;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// GET /api/users/page and GET /api/projectMasters/page serve the same list as GET /api/users and
/// GET /api/projectMasters (same scope, same order), filtered (the search follows Utilities/SearchText) and cut
/// into pages. The tests compare the pages with the unpaged list, so they need no rows of their own.
/// </summary>
[Collection(ApiCollection.Name)]
public class PagedListTests(ApiFixture fixture)
{
    private async Task<JsonObject> Page(string viewer, string url)
    {
        var response = await fixture.Factory.ClientFor(viewer).GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Json.Read(response)).AsObject();
    }

    private async Task<List<JsonNode>> All(string viewer, string url)
    {
        var response = await fixture.Factory.ClientFor(viewer).GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Json.Read(response)).AsArray().Select(n => n!).ToList();
    }

    private static List<string> Ids(IEnumerable<JsonNode?> rows) => rows.Select(r => r!["id"]!.GetValue<string>()).ToList();

    // ---- users

    [Fact]
    public async Task Users_pages_stitched_together_are_the_unpaged_list_in_the_same_order()
    {
        var all = Ids(await All(Seed.Admin, "/api/users"));
        Assert.True(all.Count > 3, "the seed has several users");

        var stitched = new List<string>();
        for (var page = 1; page <= (all.Count + 2) / 3; page++)
        {
            var body = await Page(Seed.Admin, $"/api/users/page?pageSize=3&page={page}");
            Assert.Equal(all.Count, body["total"]!.GetValue<int>());
            stitched.AddRange(Ids(body["items"]!.AsArray()));
        }

        Assert.Equal(all, stitched);
    }

    [Theory]
    [InlineData("search=ST")]
    [InlineData("search=%20st")]
    [InlineData("search=nothing-matches")]
    [InlineData("role=ST")]
    [InlineData("role=all")]
    [InlineData("directionId=dir-a")]
    [InlineData("directionId=dir-a&role=ST")]
    [InlineData("divisionId=div-b")]
    [InlineData("search=user&role=SM&directionId=dir-a")]
    [InlineData("search=sigao")]
    [InlineData("search=%20%20st%20%20")]
    [InlineData("directionId=%20dir-a%20")]
    public async Task Users_filters_pick_what_the_page_picks_in_the_browser(string query)
    {
        var rows = await All(Seed.Admin, "/api/users");
        var p = System.Web.HttpUtility.ParseQueryString(query);
        bool Any(string? v) => string.IsNullOrEmpty(v) || v == "all";
        var expected = Ids(rows.Where(u =>
            SearchText.Matches(SearchText.Words(p["search"]), u["fullName"]!.GetValue<string>(), u["email"]?.GetValue<string>())
            && (Any(p["role"]) || u["role"]!.GetValue<string>() == p["role"])
            && (Any(p["directionId"]?.Trim()) || u["directionId"]?.GetValue<string>() == p["directionId"]!.Trim())
            && (Any(p["divisionId"]) || u["divisionId"]?.GetValue<string>() == p["divisionId"])));

        var body = await Page(Seed.Admin, $"/api/users/page?pageSize=100&{query}");

        Assert.Equal(expected, Ids(body["items"]!.AsArray()));
        Assert.Equal(expected.Count, body["total"]!.GetValue<int>());
    }

    [Fact]
    public async Task Users_search_ignores_case_accents_spaces_and_word_order()
    {
        var name = (await All(Seed.Admin, "/api/users"))[0]["fullName"]!.GetValue<string>();
        var longest = name.Split(' ').OrderByDescending(w => w.Length).First();
        var middle = longest.Length > 3 ? longest.Substring(1, 3) : longest; // a part of one word

        foreach (var input in new[] { middle.ToUpperInvariant(), "  " + middle + "  ", name, string.Join(' ', name.Split(' ').Reverse()) })
            Assert.True((await Page(Seed.Admin, $"/api/users/page?search={Uri.EscapeDataString(input)}"))["total"]!.GetValue<int>() >= 1, input);
        Assert.Equal(0, (await Page(Seed.Admin, $"/api/users/page?search={Uri.EscapeDataString(middle + " nothing-matches")}"))["total"]!.GetValue<int>());
    }

    [Fact]
    public async Task Users_search_finds_the_email()
    {
        var email = (await All(Seed.Admin, "/api/users"))[0]["email"]!.GetValue<string>();

        var body = await Page(Seed.Admin, $"/api/users/page?search={Uri.EscapeDataString(email.ToUpperInvariant())}");
        Assert.Contains(email, body["items"]!.AsArray().Select(u => u!["email"]!.GetValue<string>()));
    }

    [Fact]
    public async Task Users_page_bounds()
    {
        var total = (await All(Seed.Admin, "/api/users")).Count;

        var past = await Page(Seed.Admin, "/api/users/page?pageSize=5&page=999");
        Assert.Empty(past["items"]!.AsArray());
        Assert.Equal(total, past["total"]!.GetValue<int>());

        foreach (var invalid in new[] { "page=0", "page=-3", "pageSize=0", "pageSize=-1" })
        {
            var body = await Page(Seed.Admin, $"/api/users/page?{invalid}");
            Assert.Equal(total, body["total"]!.GetValue<int>());
            Assert.Equal(Math.Min(total, PageDefault), body["items"]!.AsArray().Count);
        }

        Assert.True((await Page(Seed.Admin, "/api/users/page?pageSize=100000"))["items"]!.AsArray().Count <= 100);
    }

    private const int PageDefault = 20;

    [Theory]
    [InlineData(Seed.St)]
    [InlineData(Seed.Sm)]
    [InlineData(Seed.NoAccess)]
    public async Task Users_a_viewer_sees_the_same_scope_as_on_the_unpaged_endpoint(string viewer)
    {
        var scoped = Ids(await All(viewer, "/api/users"));

        var body = await Page(viewer, "/api/users/page?pageSize=100");

        Assert.Equal(scoped, Ids(body["items"]!.AsArray()));
        Assert.Equal(scoped.Count, body["total"]!.GetValue<int>());
    }

    [Fact]
    public async Task Users_page_needs_a_signed_in_user()
    {
        var response = await fixture.Factory.CreateClient().GetAsync("/api/users/page");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---- project masters

    [Fact]
    public async Task ProjectMasters_pages_stitched_together_are_the_unpaged_list_in_the_same_order()
    {
        var all = Ids(await All(Seed.Admin, "/api/projectMasters"));
        Assert.True(all.Count >= 2);

        var stitched = new List<string>();
        for (var page = 1; page <= all.Count; page++)
        {
            var body = await Page(Seed.Admin, $"/api/projectMasters/page?pageSize=1&page={page}");
            Assert.Equal(all.Count, body["total"]!.GetValue<int>());
            stitched.AddRange(Ids(body["items"]!.AsArray()));
        }

        Assert.Equal(all, stitched);
    }

    [Theory]
    [InlineData(Seed.Admin)]
    [InlineData(Seed.St)]
    [InlineData(Seed.NoAccess)]
    public async Task ProjectMasters_options_are_the_same_projects_with_only_what_a_picker_reads(string viewer)
    {
        var all = await All(viewer, "/api/projectMasters");
        var options = await All(viewer, "/api/projectMasters/options");

        Assert.Equal(Ids(all), Ids(options));
        foreach (var (pm, option) in all.Zip(options))
        {
            Assert.Equal(["directionId", "divisionId", "expectedLaunchDate", "id", "nature", "passationMode", "priority", "title"],
                option!.AsObject().Select(kv => kv.Key).Order().ToArray());
            foreach (var key in new[] { "title", "directionId", "divisionId", "priority", "nature", "passationMode", "expectedLaunchDate" })
                Assert.Equal(pm![key]?.ToJsonString(), option[key]?.ToJsonString());
        }
    }

    [Theory]
    [InlineData("search=froid")]
    [InlineData("search=FROID")]
    [InlineData("search=PM-2026-02")]
    [InlineData("search=pm-2026")]
    [InlineData("search=nothing-matches")]
    [InlineData("priority=Moyenne")]
    [InlineData("priority=all")]
    [InlineData("directionId=dir-a")]
    [InlineData("directionId=all&priority=Moyenne&search=pm")]
    [InlineData("search=%20froid%20")]
    [InlineData("divisionId=div-a")]
    [InlineData("priority=%C3%89lev%C3%A9e")]
    public async Task ProjectMasters_filters_pick_what_the_page_picks_in_the_browser(string query)
    {
        var rows = await All(Seed.Admin, "/api/projectMasters");
        var p = System.Web.HttpUtility.ParseQueryString(query);
        bool Any(string? v) => string.IsNullOrEmpty(v) || v == "all";
        var expected = Ids(rows.Where(pm =>
            SearchText.Matches(SearchText.Words(p["search"]), pm["title"]!.GetValue<string>(),
                pm["identifier"]!.GetValue<string>(), pm["description"]?.GetValue<string>())
            && (Any(p["directionId"]) || pm["directionId"]?.GetValue<string>() == p["directionId"])
            && (Any(p["divisionId"]) || pm["divisionId"]?.GetValue<string>() == p["divisionId"])
            && (Any(p["priority"]) || pm["priority"]!.GetValue<string>() == p["priority"])));

        var body = await Page(Seed.Admin, $"/api/projectMasters/page?pageSize=100&{query}");

        Assert.Equal(expected, Ids(body["items"]!.AsArray()));
        Assert.Equal(expected.Count, body["total"]!.GetValue<int>());
    }

    [Theory]
    [InlineData(Seed.St)]
    [InlineData(Seed.Sm)]
    [InlineData(Seed.NoAccess)]
    public async Task ProjectMasters_a_viewer_sees_the_same_scope_as_on_the_unpaged_endpoint(string viewer)
    {
        var scoped = Ids(await All(viewer, "/api/projectMasters"));

        var body = await Page(viewer, "/api/projectMasters/page?pageSize=100");

        Assert.Equal(scoped, Ids(body["items"]!.AsArray()));
        Assert.Equal(scoped.Count, body["total"]!.GetValue<int>());
    }

    [Fact]
    public async Task ProjectMasters_page_bounds()
    {
        var total = (await All(Seed.Admin, "/api/projectMasters")).Count;

        var past = await Page(Seed.Admin, "/api/projectMasters/page?pageSize=1&page=999");
        Assert.Empty(past["items"]!.AsArray());
        Assert.Equal(total, past["total"]!.GetValue<int>());

        var invalid = await Page(Seed.Admin, "/api/projectMasters/page?page=0&pageSize=0");
        Assert.Equal(Math.Min(total, PageDefault), invalid["items"]!.AsArray().Count);
    }

    [Fact]
    public async Task ProjectMasters_page_needs_a_signed_in_user()
    {
        var response = await fixture.Factory.CreateClient().GetAsync("/api/projectMasters/page");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---- recent history (the dashboards' activity feed)

    private async Task<Dictionary<string, string>> DirectionByProject(string viewer)
    {
        var body = await Page(viewer, "/api/projects/summary?pageSize=0");
        return body["items"]!.AsArray().ToDictionary(r => r!["id"]!.GetValue<string>(), r => r!["directionId"]?.GetValue<string>() ?? "");
    }

    [Theory]
    [InlineData(Seed.Admin)]
    [InlineData(Seed.St)]
    [InlineData(Seed.Sm)]
    public async Task RecentHistory_is_the_latest_events_of_the_viewers_scope_and_direction(string viewer)
    {
        var scope = await DirectionByProject(viewer);
        var everything = (await All(viewer, "/api/projects/recent-history?limit=200")).ToList();
        if (viewer != Seed.Admin)
            Assert.All(everything, e => Assert.Contains(e["projectId"]!.GetValue<string>(), scope.Keys));

        foreach (var direction in scope.Values.Distinct().Where(d => d != ""))
        {
            var expected = everything.Where(e => scope.GetValueOrDefault(e["projectId"]?.GetValue<string>() ?? "") == direction)
                .Take(5).Select(e => e["id"]!.GetValue<string>()).ToList();
            var feed = await All(viewer, $"/api/projects/recent-history?limit=5&directionId={direction}");
            // the same events as the full feed's first five of that direction, however old they are
            Assert.Equal(expected, feed.Select(e => e["id"]!.GetValue<string>()).ToList());
        }
    }

    [Fact]
    public async Task RecentHistory_limit_is_bounded()
    {
        Assert.True((await All(Seed.Admin, "/api/projects/recent-history?limit=100000")).Count <= 200);
        Assert.True((await All(Seed.Admin, "/api/projects/recent-history?limit=-5")).Count <= 1);
    }

    [Fact]
    public async Task ProjectMasters_nature_mode_ppm_and_launch_year_filters_match_the_row_values()
    {
        var all = await All(Seed.Admin, "/api/projectMasters");
        Assert.NotEmpty(all);

        async Task Check(string query, Func<JsonNode, bool> keep)
        {
            var expected = Ids(all.Where(keep));
            var body = await Page(Seed.Admin, $"/api/projectMasters/page?pageSize=200&{query}");
            Assert.Equal(expected, Ids(body["items"]!.AsArray()));
            Assert.Equal(expected.Count, body["total"]!.GetValue<int>());
        }

        var first = all[0];
        var nature = first["nature"]!.GetValue<string>();
        var mode = first["passationMode"]!.GetValue<string>();
        var year = DateTime.Parse(first["expectedLaunchDate"]!.GetValue<string>()).Year;

        await Check($"nature={nature}", r => r["nature"]!.GetValue<string>() == nature);
        await Check($"passationMode={mode}", r => r["passationMode"]!.GetValue<string>() == mode);
        await Check("ppm=yes", r => r["isPpm"]!.GetValue<bool>());
        await Check("ppm=no", r => !r["isPpm"]!.GetValue<bool>());
        await Check($"launchYear={year}", r => DateTime.Parse(r["expectedLaunchDate"]!.GetValue<string>()).Year == year);
        // "all" is no filter, and an unknown value matches nothing rather than everything
        await Check("nature=all&ppm=all&launchYear=all", _ => true);
        await Check("nature=Inconnue", _ => false);
    }
}
