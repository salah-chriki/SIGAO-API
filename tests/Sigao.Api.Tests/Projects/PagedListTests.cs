using System.Net;
using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// GET /api/users/page and GET /api/projectMasters/page serve the same list as GET /api/users and
/// GET /api/projectMasters (same scope, same order), filtered by the rules of the /users and /projects-cadres
/// pages and cut into pages. The tests compare the pages with the unpaged list, so they need no rows of their own.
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
    public async Task Users_filters_pick_what_the_page_picks_in_the_browser(string query)
    {
        var rows = await All(Seed.Admin, "/api/users");
        var p = System.Web.HttpUtility.ParseQueryString(query);
        bool Any(string? v) => string.IsNullOrEmpty(v) || v == "all";
        var expected = Ids(rows.Where(u =>
            (string.IsNullOrEmpty(p["search"]) || u["fullName"]!.GetValue<string>().Contains(p["search"]!, StringComparison.OrdinalIgnoreCase))
            && (Any(p["role"]) || u["role"]!.GetValue<string>() == p["role"])
            && (Any(p["directionId"]) || u["directionId"]?.GetValue<string>() == p["directionId"])
            && (Any(p["divisionId"]) || u["divisionId"]?.GetValue<string>() == p["divisionId"])));

        var body = await Page(Seed.Admin, $"/api/users/page?pageSize=100&{query}");

        Assert.Equal(expected, Ids(body["items"]!.AsArray()));
        Assert.Equal(expected.Count, body["total"]!.GetValue<int>());
    }

    [Fact]
    public async Task Users_search_is_case_insensitive_and_not_trimmed()
    {
        var first = (await All(Seed.Admin, "/api/users"))[0]["fullName"]!.GetValue<string>();
        var middle = first.Substring(1, Math.Min(3, first.Length - 1));

        Assert.True((await Page(Seed.Admin, $"/api/users/page?search={Uri.EscapeDataString(middle.ToUpperInvariant())}"))["total"]!.GetValue<int>() >= 1);
        Assert.Equal(0, (await Page(Seed.Admin, $"/api/users/page?search={Uri.EscapeDataString("  " + middle)}"))["total"]!.GetValue<int>());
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
    [InlineData("search=froid")]
    [InlineData("search=FROID")]
    [InlineData("search=PM-2026-02")]
    [InlineData("search=pm-2026")]
    [InlineData("search=nothing-matches")]
    [InlineData("priority=Moyenne")]
    [InlineData("priority=all")]
    [InlineData("directionId=dir-a")]
    [InlineData("directionId=all&priority=Moyenne&search=pm")]
    public async Task ProjectMasters_filters_pick_what_the_page_picks_in_the_browser(string query)
    {
        var rows = await All(Seed.Admin, "/api/projectMasters");
        var p = System.Web.HttpUtility.ParseQueryString(query);
        bool Any(string? v) => string.IsNullOrEmpty(v) || v == "all";
        var expected = Ids(rows.Where(pm =>
            (string.IsNullOrEmpty(p["search"])
                || pm["title"]!.GetValue<string>().Contains(p["search"]!, StringComparison.OrdinalIgnoreCase)
                || pm["identifier"]!.GetValue<string>().Contains(p["search"]!, StringComparison.OrdinalIgnoreCase))
            && (Any(p["directionId"]) || pm["directionId"]?.GetValue<string>() == p["directionId"])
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
}
