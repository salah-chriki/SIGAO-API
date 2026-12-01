using System.Net;
using System.Text.Json.Nodes;
using Sigao.Api.Tests.Infrastructure;
using sigao.api.DTOs;
using sigao.api.Utilities;

namespace Sigao.Api.Tests.Projects;

/// <summary>The alert centre: its rules (Utilities/AlertRules, DaoFollowUp.PendingActions) and GET /api/alerts per role.</summary>
[Collection(ApiCollection.Name)]
public class AlertTests(ApiFixture fixture)
{
    private static readonly DateTime Today = new(2026, 11, 12);

    private static DashboardProjectDto Project(string stage, DateTime? launch = null, int revisions = 0, decimal budget = 300_000,
        IEnumerable<(string Action, DateTime Date)>? history = null, params DashboardMarketDto[] markets) => new()
    {
        Id = "p1",
        Name = "Nettoyage",
        Stage = stage,
        DirectionId = "dir",
        DivisionId = "div",
        Dao = new DashboardDaoDto
        {
            Title = "Nettoyage",
            Stage = stage,
            Reference = "AO-1",
            ExpectedLaunchDate = launch ?? default,
            EstimatedBudget = budget,
            Revisions = Enumerable.Range(0, revisions).Select(i => new DashboardIdDto { Id = $"r{i}" }).ToList(),
        },
        History = (history ?? new[] { ("DAO_CREATED", Today) })
            .Select(h => new DashboardHistoryDto { Action = h.Action, ActionDate = h.Date, Timestamp = h.Date, Stage = stage })
            .ToList(),
        Markets = markets.ToList(),
    };

    private static DashboardMarketDto Market(bool holder = false, bool st = false, bool? approved = null, bool? budget = null,
        string stage = "CONTRACTING", decimal awarded = 0, string id = "m1") => new()
    {
        Id = id,
        Reference = "M-1",
        Stage = stage,
        AwardedAmount = awarded,
        Contract = new DashboardContractDto { SignedByHolder = holder, SignedByST = st, MarketApproved = approved, BudgetApproved = budget },
    };

    private static List<AlertDto> Alerts(DashboardProjectDto p, ISet<DocumentCategory>? documents = null, string[]? noActor = null,
        AlertRules.MarketEvent[]? events = null) =>
        AlertRules.ForProject(new AlertRules.Input
        {
            Project = p,
            Documents = documents?.ToHashSet(),
            RolesWithoutActor = noActor,
            MarketEvents = events ?? Array.Empty<AlertRules.MarketEvent>(),
        }, Today);

    private static AlertDto Single(List<AlertDto> alerts, string type) => Assert.Single(alerts, a => a.Type == type);

    // ---- pending actions: the inbox's rules

    [Fact]
    public void Pending_actions_name_the_same_roles_as_the_follow_up_filter()
    {
        var cases = new[]
        {
            Array.Empty<DashboardMarketDto>(),
            new[] { Market() },
            new[] { Market(holder: true) },
            new[] { Market(holder: true, st: true) },
            new[] { Market(holder: true, st: true, approved: true) },
            new[] { Market(holder: true, st: true, approved: true, budget: true) },
            new[] { Market(holder: true), Market(holder: true, st: true, approved: true, id: "m2") },
            new[] { Market(stage: "EXECUTION") },
        };
        foreach (var markets in cases)
            Assert.Equal(DaoFollowUp.RolesWaitedOn("CONTRACTING", markets),
                DaoFollowUp.PendingActions("CONTRACTING", markets, false, false).Select(a => a.Role).Distinct());
        foreach (var stage in new[] { "ELABORATION", "EXAMEN_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION", "TENDERING", "AWARDING", "EXECUTION" })
            Assert.Equal(DaoFollowUp.RolesWaitedOn(stage, null), DaoFollowUp.PendingActions(stage, null, false, false).Select(a => a.Role));
    }

    [Fact]
    public void Sm_contracting_steps_follow_the_contract()
    {
        var market = Market(holder: true, st: true, approved: true, budget: true, awarded: 1_000_000);
        Assert.Equal("Viser le marché", DaoFollowUp.SmContractingStep(market));
        market.AwardedAmount = 999_999;
        Assert.Equal("Notifier l’approbation au titulaire", DaoFollowUp.SmContractingStep(market));
        Assert.Equal("Enregistrer la signature du titulaire", DaoFollowUp.SmContractingStep(Market()));
        Assert.Null(DaoFollowUp.SmContractingStep(Market(holder: true)));
    }

    [Fact]
    public void Action_alerts_escalate_with_the_wait()
    {
        var fresh = Single(Alerts(Project("VALIDATION_CE", history: new[] { ("DAO_VALIDATED_SM", Today.AddDays(-2)) })), AlertRules.Types.ActionPending);
        Assert.Equal(("info", 2, "CE"), (fresh.Severity, fresh.Days!.Value, fresh.ActorRoles.Single()));
        Assert.Equal("Examiner et valider le DAO", fresh.Message);

        var longWait = Single(Alerts(Project("VALIDATION_CE", history: new[] { ("DAO_VALIDATED_SM", Today.AddDays(-7)) })), AlertRules.Types.ActionPending);
        Assert.Equal("warning", longWait.Severity);
        var stalled = Single(Alerts(Project("VALIDATION_CE", history: new[] { ("DAO_VALIDATED_SM", Today.AddDays(-14)) })), AlertRules.Types.ActionPending);
        Assert.Equal("critical", stalled.Severity);

        // a returned DAO is a turn like any other (the inbox lists it first, marked « Retourné »): an alert only once
        // its wait is long; a draft is the author's own business, never critical
        var returned = Single(Alerts(Project("ELABORATION", revisions: 1)), AlertRules.Types.ActionPending);
        Assert.Equal(("info", "Corriger le DAO retourné", "ST"), (returned.Severity, returned.Message, returned.ActorRoles.Single()));
        var oldDraft = Single(Alerts(Project("ELABORATION", history: new[] { ("DAO_CREATED", Today.AddDays(-60)), ("DAO_DRAFT_SAVED", Today) })), AlertRules.Types.DraftPending);
        Assert.Equal(("warning", 60), (oldDraft.Severity, oldDraft.Days!.Value)); // saving the draft doesn't restart the clock

        // the SB's reserve on the estimation is the SM's to settle: said on the turn, routine until the wait is long
        var reserve = Single(Alerts(Project("READY_FOR_PUBLICATION", history: new[] { ("DAO_ESTIMATION_REJECTED_SB", Today) })), AlertRules.Types.ActionPending);
        Assert.Equal(("info", "Réserve du SB sur l’estimation"), (reserve.Severity, reserve.Detail));
        var oldReserve = Single(Alerts(Project("READY_FOR_PUBLICATION", history: new[] { ("DAO_ESTIMATION_REJECTED_SB", Today.AddDays(-7)) })), AlertRules.Types.ActionPending);
        Assert.Equal("warning", oldReserve.Severity);
    }

    [Fact]
    public void Nothing_past_contracting()
    {
        foreach (var stage in AlertRules.OutOfWorkflowStages)
            Assert.Empty(Alerts(Project(stage, launch: Today.AddDays(-30)), new HashSet<DocumentCategory>(), new[] { "ST", "SM" }));
    }

    // ---- deadlines

    [Fact]
    public void Launch_late_or_close()
    {
        var late = Single(Alerts(Project("EXAMEN_SM", launch: Today.AddDays(-3))), AlertRules.Types.LaunchLate);
        Assert.Equal(("warning", 3, "SM", "Lancement prévu dépassé de 3 jours"), (late.Severity, late.Days!.Value, late.ActorRoles.Single(), late.Message));
        Assert.Equal("critical", Single(Alerts(Project("ELABORATION", launch: Today.AddDays(-8))), AlertRules.Types.LaunchLate).Severity);

        Assert.Equal("Lancement prévu aujourd’hui", Single(Alerts(Project("VALIDATION_CE", launch: Today)), AlertRules.Types.LaunchSoon).Message);
        Assert.Equal(7, Single(Alerts(Project("VALIDATION_CE", launch: Today.AddDays(7))), AlertRules.Types.LaunchSoon).Days);
        Assert.DoesNotContain(Alerts(Project("VALIDATION_CE", launch: Today.AddDays(8))), a => a.Category is "deadline" or "overdue");
        // launched: the schedule takes over
        Assert.DoesNotContain(Alerts(Project("TENDERING", launch: Today.AddDays(-30))), a => a.Type is "LAUNCH_LATE" or "LAUNCH_SOON");
        // no date entered
        Assert.DoesNotContain(Alerts(Project("ELABORATION")), a => a.Type is "LAUNCH_LATE" or "LAUNCH_SOON");
    }

    [Fact]
    public void Milestones_of_the_schedule()
    {
        // launched by the CE 40 days ago, small budget: the opening was due 21 days after, 19 days ago
        var tendering = Project("TENDERING", history: new[] { ("DAO_VALIDATED_CE", Today.AddDays(-40)) });
        var opening = Single(Alerts(tendering), AlertRules.Types.MilestoneOverdue);
        Assert.Equal(("critical", 19, "Ouverture des plis : 19 jours de retard", "Appel d’offres"), (opening.Severity, opening.Days!.Value, opening.Message, opening.Detail));
        Assert.Equal("/dao/p1?tab=echeancier", opening.Href);
        Assert.Equal(Today.AddDays(-19), opening.DueDate);

        // opened 5 days late: the completion moves by as much (planned at −39 + 41 = +2, now +7)
        var awarding = Project("AWARDING", history: new[] { ("DAO_VALIDATED_CE", Today.AddDays(-39)), ("BIDDING_CLOSED_OPENING_PLIS", Today.AddDays(-13)) });
        var completion = Single(Alerts(awarding), AlertRules.Types.MilestoneSoon);
        Assert.Equal(("Achèvement (jugement définitif) : échéance dans 7 jours", 7), (completion.Message, completion.Days!.Value));

        // a contracting market: its approval, after the AO's milestones; the ST's signature is what it waits on
        var contracting = Project("CONTRACTING",
            history: new[] { ("DAO_VALIDATED_CE", Today.AddDays(-80)), ("BIDDING_CLOSED_OPENING_PLIS", Today.AddDays(-59)), ("DEFINITIVE_JUDGEMENT", Today.AddDays(-39)) },
            markets: Market(holder: true));
        var approval = Single(Alerts(contracting), AlertRules.Types.MilestoneOverdue);
        Assert.Equal(("Approbation : 24 jours de retard", "m1", "ST"), (approval.Message, approval.MarketId, approval.ActorRoles.Single()));
        Assert.Equal("Marché M-1 · 3 autres jalons dépassés ensuite", approval.Detail);

        // approved on time: the next one (no visa under 2.5 M) is the notification, due the same day
        var approved = Alerts(contracting, events: new[] { new AlertRules.MarketEvent("m1", "MARKET_APPROVED_SM", Today.AddDays(-24)) });
        Assert.Equal("Notification de l’approbation : 24 jours de retard", Single(approved, AlertRules.Types.MilestoneOverdue).Message);
    }

    // ---- documents and workflow

    [Fact]
    public void Missing_and_expected_documents()
    {
        var some = new HashSet<DocumentCategory> { DocumentCategory.Cps, DocumentCategory.Rc };
        var draft = Single(Alerts(Project("ELABORATION"), some), AlertRules.Types.DocumentsMissing);
        Assert.Equal(("info", "2 pièces obligatoires manquantes", "ST", "/dao/p1?tab=dossier"), (draft.Severity, draft.Message, draft.ActorRoles.Single(), draft.Href));
        // an incomplete draft matters once it came back, or its launch is close
        Assert.Equal("warning", Single(Alerts(Project("ELABORATION", revisions: 1), some), AlertRules.Types.DocumentsMissing).Severity);
        Assert.Equal("warning", Single(Alerts(Project("ELABORATION", launch: Today.AddDays(5)), some), AlertRules.Types.DocumentsMissing).Severity);
        Assert.Equal("warning", Single(Alerts(Project("VALIDATION_CE"), some), AlertRules.Types.DocumentsMissing).Severity);
        Assert.Equal("À joindre avant de soumettre au SM : Avis de l’appel d’offres, Note de présentation.", draft.Detail);
        // the CE can't add pieces: the alert goes to supervision only, saying where the dossier is
        var atCe = Single(Alerts(Project("VALIDATION_CE"), some), AlertRules.Types.DocumentsMissing);
        Assert.Empty(atCe.ActorRoles);
        Assert.Equal("Ouvrir le dossier", atCe.ActionLabel);
        Assert.EndsWith("Le dossier est chez : CE.", atCe.Detail);
        Assert.Empty(AlertRules.ForViewer([atCe], "CE"));
        Assert.Single(AlertRules.ForViewer([atCe], "Admin"));
        // the SM, holding it in validation, can send it back: still addressed
        Assert.Equal("SM", Single(Alerts(Project("EXAMEN_SM"), some), AlertRules.Types.DocumentsMissing).ActorRoles.Single());
        // « Prêt pour publication » is still preparation: the SM is told before publishing it without its pieces
        var beforePublication = Single(Alerts(Project("READY_FOR_PUBLICATION"), some), AlertRules.Types.DocumentsMissing);
        Assert.Equal(("warning", "SM"), (beforePublication.Severity, beforePublication.ActorRoles.Single()));

        var all = new HashSet<DocumentCategory>(DossierPolicyRequired());
        Assert.DoesNotContain(Alerts(Project("ELABORATION"), all), a => a.Category == "document");
        Assert.Equal("Accord du DG non joint au dossier", Single(Alerts(Project("READY_FOR_PUBLICATION"), all), AlertRules.Types.DocumentExpected).Message);
        Assert.Equal("Marché non joint au dossier", Single(Alerts(Project("CONTRACTING", markets: Market()), all), AlertRules.Types.DocumentExpected).Message);
        // dossier rules off: no document alert
        Assert.DoesNotContain(Alerts(Project("ELABORATION"), documents: null), a => a.Category == "document");
    }

    [Fact]
    public void Pieces_to_read_are_said_on_the_validators_action()
    {
        var alerts = Alerts(Project("VALIDATION_CE"));
        AlertRules.AddDocumentsToRead(alerts, Project("VALIDATION_CE"), "CE", new[] { "cps.pdf", "rc.pdf" });
        var action = Single(alerts, AlertRules.Types.ActionPending);
        Assert.Equal("À lire avant de valider : cps.pdf, rc.pdf.", action.Detail);
        Assert.DoesNotContain(alerts, a => a.Type == AlertRules.Types.DocumentsToRead);

        // no action of theirs on it: an alert of its own
        var none = new List<AlertDto>();
        AlertRules.AddDocumentsToRead(none, Project("VALIDATION_CE"), "CE", new[] { "cps.pdf" });
        Assert.Equal("1 pièce à lire avant de valider", Single(none, AlertRules.Types.DocumentsToRead).Message);

        // a long list is cut after three names
        Assert.Equal("a, b, c et 2 autres", AlertRules.FewNames(new[] { "a", "b", "c", "d", "e" }));
        Assert.Equal("a, b, c et 1 autre", AlertRules.FewNames(new[] { "a", "b", "c", "d" }));
    }

    private static IEnumerable<DocumentCategory> DossierPolicyRequired() => sigao.api.Services.DossierPolicy.RequiredToSubmit;

    [Fact]
    public void Workflow_anomalies()
    {
        var blocked = Single(Alerts(Project("VALIDATION_CE"), noActor: new[] { "CE", "SB" }), AlertRules.Types.NoActor);
        Assert.Equal(("critical", "Aucun utilisateur CE ne peut agir sur ce dossier"), (blocked.Severity, blocked.Message));
        Assert.Equal(new[] { "Admin", "FunctionalAdmin" }, blocked.ActorRoles);
        Assert.Single(Alerts(Project("CONTRACTING")), a => a.Type == AlertRules.Types.ContractingWithoutMarket);
    }

    // ---- who sees what

    [Fact]
    public void Each_role_sees_its_own()
    {
        List<AlertDto> Fresh() =>
        [
            .. Alerts(Project("VALIDATION_CE", launch: Today.AddDays(-10)), noActor: new[] { "CE" }),
            .. Alerts(Project("ELABORATION")),
        ];
        // the CE's fresh turn is routine (its inbox lists it), and the late launch is not the CE's to fix (it can't
        // publish): nothing for the CE; supervision sees the late launch, with where the dossier is
        Assert.Empty(AlertRules.ForViewer(Fresh(), "CE"));
        var lateAtCe = Single(Fresh(), AlertRules.Types.LaunchLate);
        Assert.Empty(lateAtCe.ActorRoles);
        Assert.EndsWith("Le dossier est chez : CE.", lateAtCe.Detail);
        // with the ST or the SM holding it, they are told
        Assert.Equal(new[] { "SM" }, Single(Alerts(Project("EXAMEN_SM", launch: Today.AddDays(-10))), AlertRules.Types.LaunchLate).ActorRoles);
        Assert.Empty(AlertRules.ForViewer(Fresh(), "ST"));
        Assert.Empty(AlertRules.ForViewer(Fresh(), "SM"));
        Assert.Empty(AlertRules.ForViewer(Fresh(), "SOR"));

        // supervision: no drafts, no routine turn; the access managers own the blocked dossier
        var admin = AlertRules.ForViewer(Fresh(), "Admin");
        Assert.Equal(new[] { "NO_ACTOR", "LAUNCH_LATE" }, admin.Select(a => a.Type));
        Assert.Equal((true, "/users"), (admin[0].ForMe, admin[0].Href));
        Assert.False(admin[1].ForMe);
        var consultant = Single(AlertRules.ForViewer(Fresh(), "Consultant"), AlertRules.Types.NoActor);
        Assert.Equal((false, "/dao/p1?tab=acteurs"), (consultant.ForMe, consultant.Href));
        Assert.Equal(new[] { "NO_ACTOR" }, AlertRules.ForViewer(Fresh(), "FunctionalAdmin").Select(a => a.Type));

        // a draft's missing pieces are its author's business until they matter (the dossier page lists them)
        var incompleteDraft = Alerts(Project("ELABORATION"), new HashSet<DocumentCategory>());
        Assert.Contains(incompleteDraft, a => a.Type == AlertRules.Types.DocumentsMissing && a.Severity == "info");
        Assert.Empty(AlertRules.ForViewer(incompleteDraft, "ST"));
        Assert.Empty(AlertRules.ForViewer(Alerts(Project("ELABORATION"), new HashSet<DocumentCategory>()), "Admin"));
        // once the launch is close, they matter: shown
        var closeLaunch = Alerts(Project("ELABORATION", launch: Today.AddDays(3)), new HashSet<DocumentCategory>());
        Assert.Contains(AlertRules.ForViewer(closeLaunch, "ST"), a => a.Type == AlertRules.Types.DocumentsMissing);

        // no viewer is ever shown an info-level alert
        foreach (var role in new[] { "ST", "SM", "CE", "SB", "Admin", "Consultant", "FunctionalAdmin" })
            Assert.DoesNotContain(AlertRules.ForViewer([.. Fresh(), .. incompleteDraft], role), a => a.Severity == "info");
    }

    // ---- GET /api/alerts

    private static async Task<JsonArray> Get(HttpClient client, string? projectId = null)
    {
        var response = await client.GetAsync(projectId == null ? "/api/alerts" : $"/api/alerts?projectId={projectId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Json.Read(response))["alerts"]!.AsArray();
    }

    private static string[] Types(JsonArray alerts) => alerts.Select(a => a!["type"]!.GetValue<string>()).ToArray();

    [Fact]
    public async Task Alerts_endpoint_per_role()
    {
        // direction B: an ST but no SM, CE or SB has access there
        var otherSt = fixture.Factory.ClientFor(Seed.OtherSt);
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        var id = await ProjectApi.Create(admin, "Alertes B", initiator: Seed.OtherSt, direction: Seed.DirectionB, division: Seed.DivisionB);

        // a draft planned for April 2026: late (the draft itself is a routine turn, in the inbox, not an alert)
        var mine = await Get(otherSt, id);
        Assert.Equal(new[] { "LAUNCH_LATE" }, Types(mine));
        Assert.Equal("critical", mine[0]!["severity"]!.GetValue<string>());
        Assert.True(mine[0]!["forMe"]!.GetValue<bool>());

        await ProjectApi.Patch(admin, id, p => p["dao"]!["stage"] = "EXAMEN_SM");
        Assert.Empty(await Get(otherSt, id)); // the SM's turn now

        // nobody can validate it: the administrator is told, with the way to fix it
        var supervised = await Get(admin, id);
        Assert.Equal("NO_ACTOR", Types(supervised)[0]);
        Assert.Contains("LAUNCH_LATE", Types(supervised));
        Assert.DoesNotContain("DRAFT_PENDING", Types(supervised));
        var noActor = supervised.Single(a => a!["type"]!.GetValue<string>() == "NO_ACTOR")!;
        Assert.Equal(("/users", true), (noActor["href"]!.GetValue<string>(), noActor["forMe"]!.GetValue<bool>()));
        Assert.Contains("SM", noActor["message"]!.GetValue<string>());

        // out of scope
        Assert.Equal(HttpStatusCode.Forbidden, (await fixture.Factory.ClientFor(Seed.Sm).GetAsync($"/api/alerts?projectId={id}")).StatusCode);
        Assert.DoesNotContain(await Get(fixture.Factory.ClientFor(Seed.Sm)), a => a!["projectId"]!.GetValue<string>() == id);
        Assert.Empty(await Get(fixture.Factory.ClientFor(Seed.Sor)));
        Assert.Empty(await Get(fixture.Factory.ClientFor(Seed.NoAccess)));
    }

    [Fact]
    public async Task Top_returns_the_most_urgent_alerts_and_the_count_of_all()
    {
        var admin = fixture.Factory.ClientFor(Seed.Admin);
        await ProjectApi.Create(admin, "Alertes top 1", initiator: Seed.OtherSt, direction: Seed.DirectionB, division: Seed.DivisionB);
        await ProjectApi.Create(admin, "Alertes top 2", initiator: Seed.OtherSt, direction: Seed.DirectionB, division: Seed.DivisionB);

        var full = await Json.Read(await admin.GetAsync("/api/alerts"));
        var visible = full["alerts"]!.AsArray().Where(a => a!["severity"]!.GetValue<string>() != "info").ToList();
        Assert.True(visible.Count >= 2);
        Assert.Equal(visible.Count, full["total"]!.GetValue<int>());
        Assert.Equal(visible.Count(a => a!["severity"]!.GetValue<string>() == "critical"), full["criticalCount"]!.GetValue<int>());

        // the header's form: the first alerts in the same order, the totals of the whole list
        var top = await Json.Read(await admin.GetAsync("/api/alerts?top=1"));
        Assert.Equal(visible[0]!["id"]!.GetValue<string>(), Assert.Single(top["alerts"]!.AsArray())!["id"]!.GetValue<string>());
        Assert.Equal(visible.Count, top["total"]!.GetValue<int>());
        Assert.Equal(full["criticalCount"]!.GetValue<int>(), top["criticalCount"]!.GetValue<int>());

        // the cached list is not cut by an earlier ?top= request
        Assert.Equal(full["alerts"]!.AsArray().Count, (await Json.Read(await admin.GetAsync("/api/alerts")))["alerts"]!.AsArray().Count);
    }
}
