using System.Net;
using Sigao.Api.Tests.Infrastructure;
using sigao.api.DTOs;
using sigao.api.Utilities;

namespace Sigao.Api.Tests.Projects;

/// <summary>A3: the /daos list's column sort (Utilities/SummarySort, GET /projects/summary?sort=).</summary>
[Collection(ApiCollection.Name)]
public class SummarySortTests(ApiFixture fixture)
{
    private static ProjectSummaryRow Row(string id, string? reference = null, string? title = null, string? stage = null,
        DateTime? launch = null, decimal[]? budgets = null, bool dao = true) => new()
    {
        Id = id,
        DaoId = dao ? $"dao-{id}" : null,
        DaoReference = reference,
        DaoTitle = title,
        DaoStage = stage,
        DaoExpectedLaunchDate = launch,
        LotBudgets = (budgets ?? Array.Empty<decimal>()).ToList(),
    };

    private static string Ids(List<ProjectSummaryRow> rows) => string.Join(",", rows.Select(r => r.Id));

    [Fact]
    public void No_or_unknown_sort_keeps_the_default_order()
    {
        var rows = new List<ProjectSummaryRow> { Row("a"), Row("b"), Row("c") };
        Assert.Equal("a,b,c", Ids(SummarySort.Apply(rows, null)));
        Assert.Equal("a,b,c", Ids(SummarySort.Apply(rows, "inconnu")));
        Assert.Null(SummarySort.Parse("  "));
        Assert.Equal(("lancement", true), SummarySort.Parse(" -Lancement "));
    }

    [Fact]
    public void References_sort_by_year_then_number_and_blanks_come_last_both_ways()
    {
        var rows = new List<ProjectSummaryRow>
        {
            Row("none"), Row("r100", "100/2025"), Row("r12", "12/2026"), Row("r9", "9/2025"),
        };
        Assert.Equal("r9,r100,r12,none", Ids(SummarySort.Apply(rows, "reference")));
        Assert.Equal("r12,r100,r9,none", Ids(SummarySort.Apply(rows, "-reference")));
    }

    [Fact]
    public void Stages_follow_the_workflow_and_ties_keep_the_default_order()
    {
        var rows = new List<ProjectSummaryRow>
        {
            Row("t", stage: "TENDERING"), Row("e1", stage: "ELABORATION"), Row("c", stage: "VALIDATION_CE"), Row("e2", stage: "ELABORATION"),
        };
        Assert.Equal("e1,e2,c,t", Ids(SummarySort.Apply(rows, "etape")));
        Assert.Equal("t,c,e1,e2", Ids(SummarySort.Apply(rows, "-etape")));
    }

    [Fact]
    public void Titles_ignore_case_and_accents_budgets_sum_the_lots_waits_use_the_last_activity()
    {
        var titled = new List<ProjectSummaryRow> { Row("b", title: "béton"), Row("a", title: "Acier"), Row("e", title: "Électricité") };
        Assert.Equal("a,b,e", Ids(SummarySort.Apply(titled, "titre")));

        var budgets = new List<ProjectSummaryRow>
        {
            Row("small", budgets: new[] { 100m }), Row("nodao", dao: false), Row("big", budgets: new[] { 300m, 400m }),
        };
        Assert.Equal("big,small,nodao", Ids(SummarySort.Apply(budgets, "-budget")));

        var waits = new List<ProjectSummaryRow> { Row("recent"), Row("never"), Row("old") };
        var activity = new Dictionary<string, DateTime> { ["recent"] = new(2026, 11, 10), ["old"] = new(2026, 9, 1) };
        Assert.Equal("old,recent,never", Ids(SummarySort.Apply(waits, "attente", activity)));
    }

    [Fact]
    public async Task The_summary_endpoint_sorts_before_paging()
    {
        var api = fixture.Factory;
        var tag = $"Tri{Guid.NewGuid():N}"[..12];
        var launches = new[] { ("mid", "2030-06-01"), ("early", "2030-01-15"), ("late", "2030-12-31") };
        var names = new Dictionary<string, string>();
        foreach (var (name, launch) in launches)
        {
            var id = await ProjectApi.Create(api.ClientFor(Seed.St), $"{tag} {name}");
            names[id] = name;
            await ProjectApi.Patch(api.ClientFor(Seed.Admin), id, p => p["dao"]!["expectedLaunchDate"] = launch);
        }

        async Task<string> Names(string sort, int pageSize = 0)
        {
            var response = await api.ClientFor(Seed.Admin).GetAsync($"/api/projects/summary?search={tag}&pageSize={pageSize}&page=1{sort}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return string.Join(",", (await Json.Read(response))["items"]!.AsArray().Select(i => names[i!["id"]!.GetValue<string>()]));
        }

        Assert.Equal("late,early,mid", await Names("")); // default: newest first
        Assert.Equal("early,mid,late", await Names("&sort=lancement"));
        Assert.Equal("late,mid,early", await Names("&sort=-lancement"));
        Assert.Equal("early,mid", await Names("&sort=lancement", pageSize: 2)); // the first page of the sorted list
    }
}
