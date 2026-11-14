using sigao.api.DTOs;
using sigao.api.Utilities;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// Utilities/DashboardHistory.Keep: the events GET /api/projects/dashboard-projects still sends must give every view
/// fed by that list the same answer as the whole history. The four reads below are C# ports of the web functions (same
/// iteration order and tie rules); if one of them changes in the web app, change it here and in DashboardHistory.
/// </summary>
public class DashboardHistoryTests
{
    // task-inbox.ts lastActivity: latest date among events other than a draft save
    private static DateTime? LastActivity(List<DashboardHistoryDto> h) =>
        h.Where(e => e.Action != "DAO_DRAFT_SAVED").Select(e => (DateTime?)e.ActionDate).Max();

    // task-inbox.ts latestOf: `at >= found.at`, so on a date tie the later event in list order wins
    private static string? LatestOf(List<DashboardHistoryDto> h, params string[] actions)
    {
        (string Action, DateTime At)? found = null;
        foreach (var e in h)
            if (actions.Contains(e.Action) && (found == null || e.ActionDate >= found.Value.At))
                found = (e.Action, e.ActionDate);
        return found?.Action;
    }

    // ce-dashboard.tsx: `date > latest.date`, so on a date tie the first event in list order wins
    private static (bool Validated, DateTime Date)? CeDecision(List<DashboardHistoryDto> h)
    {
        (bool, DateTime)? latest = null;
        foreach (var e in h)
        {
            var validated = e.Action == "DAO_VALIDATED_CE";
            if (!validated && e.Action != "DAO_REVISION_REQUEST_CE") continue;
            if (latest == null || e.ActionDate > latest.Value.Item2) latest = (validated, e.ActionDate);
        }
        return latest;
    }

    // LifecycleTracker compact (stage-journey.ts): an unsuccessful declaration, and which stages appear
    private static (bool Unsuccessful, string Stages) Compact(List<DashboardHistoryDto> h) =>
        (h.Any(e => e.Action.StartsWith("TENDER_UNSUCCESSFUL", StringComparison.Ordinal)),
         string.Join(",", h.Where(e => !string.IsNullOrEmpty(e.Stage)).Select(e => e.Stage).Distinct().Order(StringComparer.Ordinal)));

    private static void AssertSameAnswers(List<DashboardHistoryDto> full, List<DashboardHistoryDto> kept)
    {
        Assert.Equal(LastActivity(full), LastActivity(kept));
        Assert.Equal(LatestOf(full, "DAO_ESTIMATION_VALIDATED_SB", "DAO_ESTIMATION_REJECTED_SB"),
            LatestOf(kept, "DAO_ESTIMATION_VALIDATED_SB", "DAO_ESTIMATION_REJECTED_SB"));
        Assert.Equal(CeDecision(full), CeDecision(kept));
        Assert.Equal(Compact(full), Compact(kept));
        // a subsequence of the history, in its order: same objects, same relative positions
        var at = -1;
        foreach (var e in kept)
        {
            var next = full.FindIndex(at + 1, x => ReferenceEquals(x, e));
            Assert.True(next > at, "kept events must keep the history's order");
            at = next;
        }
    }

    private static DashboardHistoryDto E(string action, string stage, int day) =>
        new() { Action = action, Stage = stage, ActionDate = new DateTime(2026, 1, 1).AddDays(day), Timestamp = new DateTime(2026, 1, 1).AddDays(day) };

    [Fact]
    public void Same_answers_on_random_histories()
    {
        string[] actions =
        {
            "DAO_DRAFT_SAVED", "DAO_SUBMITTED_TO_SM", "DAO_VALIDATED_CE", "DAO_REVISION_REQUEST_CE",
            "DAO_ESTIMATION_VALIDATED_SB", "DAO_ESTIMATION_REJECTED_SB", "TENDER_UNSUCCESSFUL", "TENDER_UNSUCCESSFUL_LOT",
            "DOCUMENT_UPLOADED", "MARKET_APPROVED_SM",
        };
        string[] stages = { "", "ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "TENDERING", "CONTRACTING", "EXECUTION", "CLOSED" };
        var random = new Random(20261114);
        for (var run = 0; run < 5000; run++)
        {
            // few distinct days, so date ties between the events that matter are frequent
            var full = Enumerable.Range(0, random.Next(0, 40))
                .Select(_ => E(actions[random.Next(actions.Length)], stages[random.Next(stages.Length)], random.Next(6)))
                .ToList();
            AssertSameAnswers(full, DashboardHistory.Keep(full));
        }
    }

    [Fact]
    public void Ties_keep_every_candidate_in_order()
    {
        // two SB verdicts the same day: latestOf answers the later one in list order, so both must stay, in order
        var full = new List<DashboardHistoryDto>
        {
            E("DOCUMENT_UPLOADED", "VALIDATION_SM", 9),
            E("DAO_ESTIMATION_REJECTED_SB", "VALIDATION_ESTIMATION_SB", 3),
            E("DAO_ESTIMATION_VALIDATED_SB", "VALIDATION_ESTIMATION_SB", 3),
            E("DAO_ESTIMATION_VALIDATED_SB", "VALIDATION_ESTIMATION_SB", 1),
        };
        var kept = DashboardHistory.Keep(full);
        Assert.Equal(new[] { full[0], full[1], full[2] }, kept);
        AssertSameAnswers(full, kept);
    }

    [Fact]
    public void A_long_routine_history_shrinks_to_a_few_events()
    {
        var full = Enumerable.Range(0, 200).Select(i => E("DOCUMENT_UPLOADED", "TENDERING", 200 - i)).ToList();
        full.Add(E("DAO_VALIDATED_CE", "VALIDATION_CE", 0));
        var kept = DashboardHistory.Keep(full);
        // the latest activity (also the only TENDERING event kept) and the CE decision (also VALIDATION_CE's)
        Assert.Equal(2, kept.Count);
        AssertSameAnswers(full, kept);
    }

    [Fact]
    public void Empty_and_single_histories_are_unchanged()
    {
        Assert.Empty(DashboardHistory.Keep(new List<DashboardHistoryDto>()));
        var one = new List<DashboardHistoryDto> { E("DAO_DRAFT_SAVED", "ELABORATION", 0) };
        Assert.Same(one, DashboardHistory.Keep(one));
    }
}
