using System.Net;
using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;
using sigao.api.DTOs;
using sigao.api.Models;
using sigao.api.Utilities;

namespace Sigao.Api.Tests.Projects;

/// <summary>
/// Business-alignment plan, phases 1-4: who holds a dossier and since when (DossierHold), working days (WorkingDays),
/// the server-recorded stage moves (StageTransitionRules, ProjectService) and the journey endpoint. The planted
/// scenarios A-F are those of the flow audit (flow-audit/report): each one fixes the holder and the duration a reader
/// must see.
/// </summary>
[Collection(ApiCollection.Name)]
public class FollowUpMeasureTests(ApiFixture fixture)
{
    // Fête de la Marche verte, Friday 6 November 2026
    private static readonly WorkingDays Calendar = new([new DateTime(2026, 11, 6)]);

    // ---- working days

    [Theory]
    [InlineData("2026-11-09", "2026-11-10", 1)] // Monday → Tuesday
    [InlineData("2026-11-13", "2026-11-16", 1)] // Friday → Monday
    [InlineData("2026-11-14", "2026-11-16", 1)] // Saturday → Monday
    [InlineData("2026-11-10", "2026-11-10", 0)]
    [InlineData("2026-11-10", "2026-11-02", 0)] // backwards
    [InlineData("2026-11-02", "2026-11-10", 5)] // planted A: Mon 2 → Tue 10, 6 Nov off
    [InlineData("2026-11-05", "2026-11-09", 1)] // Thursday → Monday over the holiday
    public void Working_days_skip_weekends_and_holidays(string from, string to, int expected) =>
        Assert.Equal(expected, Calendar.Between(DateTime.Parse(from), DateTime.Parse(to)));

    [Fact]
    public void Working_days_match_a_day_by_day_count_over_long_spans()
    {
        var holidays = new WorkingDays([new DateTime(2026, 1, 1), new DateTime(2026, 5, 1), new DateTime(2026, 7, 30), new DateTime(2026, 11, 6), new DateTime(2026, 11, 7)]);
        var start = new DateTime(2025, 12, 20);
        for (var span = 0; span < 400; span += 7)
        {
            for (var shift = 0; shift < 7; shift++)
            {
                var from = start.AddDays(shift);
                var to = from.AddDays(span + shift);
                var naive = 0;
                for (var d = from.AddDays(1); d <= to; d = d.AddDays(1)) if (holidays.IsWorkingDay(d)) naive++;
                Assert.Equal(naive, holidays.Between(from, to));
            }
        }
        Assert.Equal(8, WorkingDays.CalendarDays(new DateTime(2026, 11, 2), new DateTime(2026, 11, 10)));
    }

    // ---- who holds the dossier

    private static DossierHold.Holder Only(IReadOnlyList<DossierHold.Holder> holders) => Assert.Single(holders);

    private static DashboardMarketDto Market(string id = "m1", bool st = false, bool? holder = null, bool? approved = null, bool? budget = null,
        bool? visa = null, bool? notified = null, bool? handed = null, string? guarantee = null, decimal awarded = 500_000) => new()
    {
        Id = id,
        Stage = "CONTRACTING",
        AwardedAmount = awarded,
        Contract = new DashboardContractDto
        {
            SignedByST = st, SignedByHolder = holder, MarketApproved = approved, BudgetApproved = budget, MarketVisa = visa,
            ApprovalNotified = notified, PrestataireSigned = handed, FinalGuaranteeUrl = guarantee,
        },
    };

    [Fact]
    public void A_service_wait_is_counted_in_working_days_from_the_move_into_the_stage()
    {
        var h = Only(DossierHold.Holders(new DossierHold.Input { Stage = "VALIDATION_SM", StageEnteredAt = new DateTime(2026, 11, 2) }, new DateTime(2026, 11, 10)));
        Assert.Equal(("SM", DossierHold.Kinds.Service), (h.Party, h.Kind));
        Assert.Equal((5, 8), DossierHold.Elapsed(h, new DateTime(2026, 11, 10), Calendar));
    }

    [Fact]
    public void B_the_bid_window_is_held_by_the_law_until_the_opening_date_then_by_the_SM()
    {
        var input = new DossierHold.Input
        {
            Stage = "TENDERING", StageEnteredAt = new DateTime(2026, 11, 11), PublishedAt = new DateTime(2026, 11, 10), EstimatedBudget = 300_000,
        };
        var during = Only(DossierHold.Holders(input, new DateTime(2026, 11, 26)));
        Assert.Equal((DossierHold.Parties.LegalWindow, DossierHold.Kinds.Legal, "SM"), (during.Party, during.Kind, during.RecordedBy));
        Assert.Equal(new DateTime(2026, 12, 1), during.Until);
        Assert.Equal(DossierHold.Levels.Normal, DossierHold.Level(during, 30, 7, 14)); // never late

        var after = Only(DossierHold.Holders(input, new DateTime(2026, 12, 2)));
        Assert.Equal(("SM", new DateTime(2026, 12, 1)), (after.Party, after.Since));

        // from 8.7 M MAD the window is 40 days
        var big = Only(DossierHold.Holders(new DossierHold.Input
        {
            Stage = "TENDERING", StageEnteredAt = new DateTime(2026, 11, 11), PublishedAt = new DateTime(2026, 11, 10), EstimatedBudget = 9_000_000,
        }, new DateTime(2026, 12, 2)));
        Assert.Equal(new DateTime(2026, 12, 20), big.Until);
    }

    [Fact]
    public void C_contracting_waits_on_the_holder_and_the_ST_side_by_side()
    {
        var holders = DossierHold.Holders(new DossierHold.Input
        {
            Stage = "CONTRACTING", StageEnteredAt = new DateTime(2026, 10, 26), Markets = [Market()],
        }, new DateTime(2026, 11, 16));
        Assert.Equal(2, holders.Count);
        var holder = Assert.Single(holders, h => h.Party == DossierHold.Parties.Holder);
        Assert.Equal((DossierHold.Kinds.Outside, "SM"), (holder.Kind, holder.RecordedBy));
        Assert.Single(holders, h => h.Party == "ST" && h.Kind == DossierHold.Kinds.Service);
    }

    [Fact]
    public void Contracting_steps_wait_from_the_previous_step_of_the_same_market()
    {
        var approvedOn = new DateTime(2026, 11, 9);
        var holders = DossierHold.Holders(new DossierHold.Input
        {
            Stage = "CONTRACTING",
            StageEnteredAt = new DateTime(2026, 10, 1),
            Markets = [Market(st: true, holder: true, approved: true), Market("m2", st: true, holder: true, approved: true, budget: true, awarded: 2_000_000)],
            MarketEvents =
            [
                new("m1", "MARKET_SIGNED_HOLDER", new DateTime(2026, 10, 20)),
                new("m1", "MARKET_APPROVED_SM", approvedOn),
                new("m2", "BUDGET_APPROVED", new DateTime(2026, 11, 2)),
                new("m2", "SB_COMMENT_ADDED", new DateTime(2026, 11, 12)), // not a step: does not restart the wait
            ],
        }, new DateTime(2026, 11, 16));
        var sb = Assert.Single(holders, h => h.Party == "SB");
        Assert.Equal(approvedOn, sb.Since);
        Assert.Equal(["m1"], sb.MarketIds);
        var visa = Assert.Single(holders, h => h.Party == DossierHold.Parties.Control); // 2 M ≥ visa threshold
        Assert.Equal((DossierHold.Kinds.Outside, new DateTime(2026, 11, 2)), (visa.Kind, visa.Since));
    }

    [Fact]
    public void D_awarding_waits_on_the_commission()
    {
        var h = Only(DossierHold.Holders(new DossierHold.Input { Stage = "AWARDING", StageEnteredAt = new DateTime(2026, 11, 1) }, new DateTime(2026, 11, 13)));
        Assert.Equal((DossierHold.Parties.Commission, DossierHold.Kinds.Outside, "SM"), (h.Party, h.Kind, h.RecordedBy));
    }

    [Fact]
    public void E_F_a_comment_does_not_restart_the_wait_and_thresholds_judge_it()
    {
        // E: at the SM since 2 Oct; the SB's comment on 6 Nov is not a move, so the wait still starts on 2 Oct
        var h = Only(DossierHold.Holders(new DossierHold.Input { Stage = "VALIDATION_SM", StageEnteredAt = new DateTime(2026, 10, 2) }, new DateTime(2026, 11, 10)));
        var (wd, _) = DossierHold.Elapsed(h, new DateTime(2026, 11, 10), Calendar);
        Assert.Equal(26, wd);
        Assert.Equal(DossierHold.Levels.Critical, DossierHold.Level(h, wd, 7, 14));
        Assert.Equal(DossierHold.Levels.Warning, DossierHold.Level(h, wd, 20, 30)); // thresholds set for the stage
        Assert.Equal(DossierHold.Levels.Normal, DossierHold.Level(h, 6, 7, 14));
    }

    [Fact]
    public void A_draft_never_goes_past_warning()
    {
        var h = Only(DossierHold.Holders(new DossierHold.Input { Stage = "ELABORATION", StageEnteredAt = new DateTime(2026, 1, 5) }, new DateTime(2026, 11, 10)));
        Assert.True(h.Draft);
        Assert.Equal(DossierHold.Levels.Warning, DossierHold.Level(h, 200, 7, 14));
        var returned = Only(DossierHold.Holders(new DossierHold.Input { Stage = "ELABORATION", StageEnteredAt = new DateTime(2026, 1, 5), HasRevisions = true }, new DateTime(2026, 11, 10)));
        Assert.Equal(DossierHold.Levels.Critical, DossierHold.Level(returned, 200, 7, 14));
    }

    // ---- alerts follow the holder

    private static DashboardProjectDto Dossier(string stage) => new()
    {
        Id = "p1", Name = "Nettoyage", Stage = stage, DirectionId = "dir", DivisionId = "div",
        Dao = new DashboardDaoDto { Title = "Nettoyage", Stage = stage, Reference = "AO-1", EstimatedBudget = 300_000 },
        History = [new DashboardHistoryDto { Action = "SB_COMMENT_ADDED", ActionDate = new DateTime(2026, 11, 25), Timestamp = new DateTime(2026, 11, 25) }],
    };

    private static HoldDto Hold(string party, string kind, int days, string level, string? recordedBy = null) => new()
    {
        Party = party, Kind = kind, Label = DossierHold.PartyLabels[party], Step = "Étape", RecordedBy = recordedBy,
        Since = new DateTime(2026, 11, 2), WorkingDays = days, Level = level,
    };

    [Fact]
    public void No_wait_alert_during_the_legal_bid_window()
    {
        var alerts = AlertRules.ForProject(new AlertRules.Input
        {
            Project = Dossier("TENDERING"),
            FollowUp = new FollowUpDto { Holders = [Hold(DossierHold.Parties.LegalWindow, DossierHold.Kinds.Legal, 12, "normal", "SM")] },
        }, new DateTime(2026, 11, 26));
        Assert.DoesNotContain(alerts, a => a.Type == AlertRules.Types.ActionPending);
    }

    [Fact]
    public void A_wait_alert_says_who_really_holds_the_dossier_and_counts_working_days()
    {
        var alerts = AlertRules.ForProject(new AlertRules.Input
        {
            Project = Dossier("AWARDING"),
            FollowUp = new FollowUpDto { Holders = [Hold(DossierHold.Parties.Commission, DossierHold.Kinds.Outside, 15, "critical", "SM")] },
        }, new DateTime(2026, 11, 26));
        var alert = Assert.Single(alerts, a => a.Type == AlertRules.Types.ActionPending);
        Assert.Equal(("critical", 15, "ouvrés", "Commission d’appel d’offres"), (alert.Severity, alert.Days, alert.DayUnit, alert.HolderLabel));
        Assert.Equal(new DateTime(2026, 11, 2), alert.Since); // the move, not the comment of 25 Nov
        Assert.Contains("Commission", alert.Detail);
    }

    // ---- recorded moves

    [Theory]
    [InlineData(null, "ELABORATION", StageTransitionKinds.Creation)]
    [InlineData("ELABORATION", "VALIDATION_SM", StageTransitionKinds.Forward)]
    [InlineData("VALIDATION_SM", "ELABORATION", StageTransitionKinds.Return)]
    [InlineData("VALIDATION_CE", "VALIDATION_SM", StageTransitionKinds.Return)]
    [InlineData("ELABORATION", "CONTRACTING", StageTransitionKinds.Admin)]
    public void Moves_are_classified_by_the_workflow_matrix(string? from, string to, string kind) =>
        Assert.Equal(kind, StageTransitionRules.KindOf(from, to));

    [Fact]
    public void The_rebuild_reads_the_moves_from_the_actions_not_from_the_stage_tags()
    {
        var d = new DateTime(2026, 3, 2);
        StageTransitionRules.HistoryEvent E(string action, int day, string? details = null) =>
            new($"h{day}", action, details, d.AddDays(day), d.AddDays(day).AddHours(1), "u", "SM");
        var moves = StageTransitionRules.Rebuild("p", d, "AWARDING",
        [
            E("DAO_CREATED", 0), E("DAO_SUBMITTED_SM", 3), E("DAO_RETURNED_TO_ST", 5, "Compléter le CPS"), E("SB_COMMENT_ADDED", 6),
            E("DAO_SUBMITTED_SM", 8), E("DAO_SENT_TO_CE", 10), E("DAO_VALIDATED_CE", 15), E("DAO_ESTIMATION_VALIDATED_SB", 17),
            E("DAO_SIGNED_SM", 18), E("TENDER_PUBLISHED", 19), E("DAO_TRANSMITTED_COMMISSION", 20),
        ], DateTime.UtcNow);

        Assert.Equal(
            ["ELABORATION", "VALIDATION_SM", "ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION", "TENDERING", "AWARDING"],
            moves.Select(m => m.ToStage));
        Assert.All(moves, m => Assert.True(m.Reconstructed));
        var back = Assert.Single(moves, m => m.Kind == StageTransitionKinds.Return);
        Assert.Equal(("Compléter le CPS", d.AddDays(5)), (back.Remark, back.At));
        Assert.Equal(d.AddDays(20), moves.Single(m => m.ToStage == "TENDERING").At); // the consultation is not lost
        // the move into AWARDING has no action: dated by the latest one and said to be inferred
        Assert.Equal((StageTransitionRules.InferredRemark, d.AddDays(20)), (moves[^1].Remark, moves[^1].At));
        Assert.True(moves.Zip(moves.Skip(1)).All(p => p.First.At <= p.Second.At));
        Assert.True(moves.Zip(moves.Skip(1)).All(p => p.First.RecordedAt < p.Second.RecordedAt));
    }

    [Fact]
    public void The_rebuild_reads_stage_changed_details()
    {
        var at = new DateTime(2026, 5, 4);
        var moves = StageTransitionRules.Rebuild("p", at, "VALIDATION_SM",
            [new("h", "STAGE_CHANGED", "ELABORATION → VALIDATION_SM", at.AddDays(2), at.AddDays(2), "u", "Admin")], DateTime.UtcNow);
        Assert.Equal(["ELABORATION", "VALIDATION_SM"], moves.Select(m => m.ToStage));
        Assert.Null(moves[^1].Remark);
    }

    // ---- through the API: every stage change is recorded by the server, with the role at the time

    [Fact]
    public async Task Each_stage_change_is_recorded_and_the_journey_shows_durations_returns_and_reasons()
    {
        var st = fixture.Factory.ClientFor(Seed.St);
        var sm = fixture.Factory.ClientFor(Seed.Sm);
        var id = await ProjectApi.Create(st, "Parcours mesuré");

        async Task Move(HttpClient client, string user, string stage, JsonArray history, Action<JsonObject>? change = null)
        {
            var body = await ProjectApi.Full(client, id);
            body["dao"]!["stage"] = stage;
            change?.Invoke(body);
            body["history"] = history;
            var response = await client.PatchAsync($"/api/projects/{id}", Json.Body(body));
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        }

        await Move(st, Seed.St, "VALIDATION_SM", ProjectApi.History("DAO_SUBMITTED_SM", "VALIDATION_SM", Seed.St));
        await Move(sm, Seed.Sm, "ELABORATION", ProjectApi.History("DAO_RETURNED_TO_ST", "ELABORATION", Seed.Sm, details: "Compléter le CPS"),
            p => p["dao"]!["revisions"]!.AsArray().Add(new JsonObject { ["userId"] = Seed.Sm, ["from"] = "SM", ["comment"] = "Compléter le CPS", ["date"] = ApiFactory.Clock.GetUtcNow().UtcDateTime.ToString("o"), ["treated"] = false }));
        // a view that sends no history entry: the move is still recorded
        await Move(st, Seed.St, "VALIDATION_SM", new JsonArray());

        var response = await fixture.Factory.ClientFor(Seed.Admin).GetAsync($"/api/projects/{id}/journey");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var journey = (JsonObject)await Json.Read(response);
        var steps = journey["steps"]!.AsArray();
        Assert.Equal(["ELABORATION", "VALIDATION_SM", "ELABORATION", "VALIDATION_SM"], steps.Select(s => s!["toStage"]!.GetValue<string>()));
        Assert.Equal(["creation", "forward", "return", "forward"], steps.Select(s => s!["kind"]!.GetValue<string>()));
        Assert.Equal(["ST", "ST", "SM", "ST"], steps.Select(s => s!["actorRole"]!.GetValue<string>()));
        Assert.Equal("Compléter le CPS", steps[2]!["remark"]!.GetValue<string>());
        Assert.Equal(2, steps[3]!["visit"]!.GetValue<int>());
        Assert.True(steps[3]!["current"]!.GetValue<bool>());
        Assert.DoesNotContain(steps, s => s!["reconstructed"]!.GetValue<bool>());
        Assert.Equal(1, journey["returns"]!.GetValue<int>());

        var holder = journey["followUp"]!["holders"]!.AsArray().Single()!;
        Assert.Equal(("SM", "service", 0), (holder["party"]!.GetValue<string>(), holder["kind"]!.GetValue<string>(), holder["workingDays"]!.GetValue<int>()));
        Assert.True(holder["defaultThresholds"]!.GetValue<bool>());

        // the history keeps the author's role at the time
        var full = await ProjectApi.Full(fixture.Factory.ClientFor(Seed.Admin), id);
        Assert.Contains(full["history"]!.AsArray(), h => h!["action"]!.GetValue<string>() == "DAO_RETURNED_TO_ST" && h["role"]!.GetValue<string>() == "SM");
    }

    [Fact]
    public async Task The_journey_is_scoped_like_the_dossier()
    {
        var id = await ProjectApi.Create(fixture.Factory.ClientFor(Seed.St), "Parcours hors périmètre");
        var response = await fixture.Factory.ClientFor(Seed.OtherSt).GetAsync($"/api/projects/{id}/journey");
        Assert.True(response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound, response.StatusCode.ToString());
        Assert.Equal(HttpStatusCode.NotFound, (await fixture.Factory.ClientFor(Seed.Admin).GetAsync("/api/projects/nope/journey")).StatusCode);
    }

    [Fact]
    public async Task Only_the_functional_administrator_and_the_administrator_change_the_calendar()
    {
        var holiday = new { date = "2031-01-01", label = "Nouvel an" };
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Factory.ClientFor(Seed.Sm).PostAsync("/api/work-calendar/holidays", Json.Body(holiday))).StatusCode);
        var added = await fixture.Factory.ClientFor(Seed.Admin).PostAsync("/api/work-calendar/holidays", Json.Body(holiday));
        Assert.Equal(HttpStatusCode.OK, added.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await fixture.Factory.ClientFor(Seed.Admin).PostAsync("/api/work-calendar/holidays", Json.Body(holiday))).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await fixture.Factory.ClientFor(Seed.Admin)
            .PutAsync("/api/work-calendar/thresholds/VALIDATION_SM", Json.Body(new { warningDays = 10, criticalDays = 5 }))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await fixture.Factory.ClientFor(Seed.Admin)
            .PutAsync("/api/work-calendar/thresholds/AWARDING", Json.Body(new { warningDays = 10, criticalDays = 20 }))).StatusCode);

        var calendar = (JsonObject)await Json.Read(await fixture.Factory.ClientFor(Seed.Sm).GetAsync("/api/work-calendar"));
        Assert.Contains(calendar["holidays"]!.AsArray(), h => h!["label"]!.GetValue<string>() == "Nouvel an");
        var awarding = calendar["thresholds"]!.AsArray().Single(t => t!["stage"]!.GetValue<string>() == "AWARDING")!;
        Assert.Equal((10, 20, false), (awarding["warningDays"]!.GetValue<int>(), awarding["criticalDays"]!.GetValue<int>(), awarding["isDefault"]!.GetValue<bool>()));

        var holidayId = ((JsonObject)await Json.Read(added))["result"]!["id"]!.GetValue<string>();
        Assert.Equal(HttpStatusCode.OK, (await fixture.Factory.ClientFor(Seed.Admin).DeleteAsync($"/api/work-calendar/holidays/{holidayId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await fixture.Factory.ClientFor(Seed.Admin).DeleteAsync("/api/work-calendar/thresholds/AWARDING")).StatusCode);
    }

    [Fact]
    public async Task A_year_is_generated_then_a_feast_is_confirmed_with_its_source_and_moves_with_its_second_day()
    {
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Factory.ClientFor(Seed.Sm).GetAsync("/api/work-calendar/holidays/proposal/2034")).StatusCode);

        var proposal = (JsonObject)await Json.Read(await admin.GetAsync("/api/work-calendar/holidays/proposal/2034"));
        Assert.False(proposal["externalEnabled"]!.GetValue<bool>()); // off unless configured
        Assert.All(proposal["days"]!.AsArray(), d => Assert.Equal("missing", d!["state"]!.GetValue<string>()));

        var applied = (JsonObject)await Json.Read(await admin.PostAsync("/api/work-calendar/holidays/proposal/2034", null));
        var added = applied["result"]!.AsArray();
        Assert.Equal(proposal["days"]!.AsArray().Count, added.Count);
        Assert.NotNull(applied["impact"]!["checked"]);
        var fitr = added.Where(h => h!["groupKey"]!.GetValue<string>().StartsWith("AID_AL_FITR:", StringComparison.Ordinal))
            .OrderBy(h => h!["dayIndex"]!.GetValue<int>()).ToList();
        Assert.Equal(2, fitr.Count);
        Assert.All(fitr, h => Assert.Equal("provisional", h!["status"]!.GetValue<string>()));
        Assert.All(added.Where(h => h!["kind"]!.GetValue<string>() == "fixed"), h => Assert.Equal("confirmed", h!["status"]!.GetValue<string>()));

        // generating again adds nothing: every day is present
        Assert.Empty(((JsonObject)await Json.Read(await admin.PostAsync("/api/work-calendar/holidays/proposal/2034", null)))["result"]!.AsArray());

        // the Habous announce the day before the estimate: both days move back one day, confirmed, with the source
        var first = DateTime.Parse(fitr[0]!["date"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture);
        var id = fitr[0]!["id"]!.GetValue<string>();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsync($"/api/work-calendar/holidays/{id}",
            Json.Body(new { date = first.AddDays(-1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), source = "" }))).StatusCode);
        var confirmed = (JsonObject)await Json.Read(await admin.PutAsync($"/api/work-calendar/holidays/{id}",
            Json.Body(new { date = first.AddDays(-1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), source = "Communiqué du ministère des Habous" })));
        var moved = confirmed["result"]!.AsArray().OrderBy(h => h!["dayIndex"]!.GetValue<int>()).ToList();
        Assert.Equal(first.AddDays(-1), DateTime.Parse(moved[0]!["date"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(first, DateTime.Parse(moved[1]!["date"]!.GetValue<string>(), System.Globalization.CultureInfo.InvariantCulture));
        Assert.All(moved, h =>
        {
            Assert.Equal("confirmed", h!["status"]!.GetValue<string>());
            Assert.Equal("Communiqué du ministère des Habous", h["source"]!.GetValue<string>());
            Assert.NotNull(h["estimatedDate"]);
        });

        foreach (var h in added) await admin.DeleteAsync($"/api/work-calendar/holidays/{h!["id"]!.GetValue<string>()}");
    }
}
