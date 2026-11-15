using sigao.api.DTOs;
using sigao.api.Services;

namespace sigao.api.Utilities
{
    /// <summary>
    /// The alert centre's rules (GET /api/alerts), pure functions over one dossier. They reuse the rules the rest of the
    /// app already applies, so an alert never contradicts the screen it links to:
    /// - pending actions: DaoFollowUp.PendingActions = task-inbox.ts rulesFor (the inbox, the /daos "waiting for" filter);
    /// - launch: DaoFollowUp.IsLaunchLate (the /daos "En retard" filter, planned launch date);
    /// - milestones: the "Échéancier" tab (SIGAO-3 lib/project-timeline.ts, timeline-logic.ts, milestone-utils.ts);
    /// - documents: DossierPolicy (the submission gate and the validators' reading gate).
    /// The workflow ends at contractualisation: a dossier past CONTRACTING raises nothing.
    /// </summary>
    public static class AlertRules
    {
        public static class Types
        {
            public const string ActionPending = "ACTION_PENDING";
            public const string DraftPending = "DRAFT_PENDING";
            public const string LaunchLate = "LAUNCH_LATE";
            public const string LaunchSoon = "LAUNCH_SOON";
            public const string MilestoneOverdue = "MILESTONE_OVERDUE";
            public const string MilestoneSoon = "MILESTONE_SOON";
            public const string DocumentsMissing = "DOCUMENTS_MISSING";
            public const string DocumentExpected = "DOCUMENT_EXPECTED";
            public const string DocumentsToRead = "DOCUMENTS_TO_READ";
            public const string NoActor = "NO_ACTOR";
            public const string ContractingWithoutMarket = "CONTRACTING_WITHOUT_MARKET";
        }

        public static class Categories
        {
            public const string Action = "action", Overdue = "overdue", Deadline = "deadline", Document = "document", Workflow = "workflow";
        }

        public static class Severities
        {
            public const string Critical = "critical", Warning = "warning", Info = "info";
        }

        /// <summary>A dossier waiting this long on the same role is flagged (task-inbox.ts LONG_WAIT_DAYS).</summary>
        public const int LongWaitDays = 7;
        /// <summary>Waiting this long, the dossier is stalled: critical.</summary>
        public const int StalledDays = 14;
        /// <summary>A due date this close (days) raises a "deadline" alert.</summary>
        public const int SoonDays = 7;
        /// <summary>Up to this many days late is a warning, beyond it critical (project-timeline.ts SLIGHT_DELAY_DAYS).</summary>
        public const int SlightDelayDays = 7;

        public static readonly string[] OutOfWorkflowStages = ["EXECUTION", "RECEPTION", "LIQUIDATION", "CLOSED"];
        private static readonly string[] PreparationStages = DaoFollowUp.PhaseStages[DaoFollowUp.PhasePreparation];
        /// <summary>Stages whose validator must have read the required pieces before moving the DAO on (DossierPolicy).</summary>
        public static readonly string[] ReadingStages = ["VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB"];
        /// <summary>The roles that see every dossier's alerts without acting on them.</summary>
        public static readonly string[] SupervisionRoles = ["Admin", "Consultant"];
        /// <summary>The roles that can give a user access to a direction or division.</summary>
        public static readonly string[] AccessManagers = ["Admin", "FunctionalAdmin"];

        /// <summary>The history actions that mark a market's milestones (milestone-utils.ts MARKET_MILESTONE_ACTION_MAP).</summary>
        public static readonly string[] MarketMilestoneActions =
            ["MARKET_APPROVED_SM", "MARKET_VISA_SM", "APPROVAL_NOTIFIED_PROVIDER", "MARKET_HANDOVER_CONFIRMED", "SERVICE_ORDER_ISSUED"];

        public sealed record MarketEvent(string MarketId, string Action, DateTime Date);

        public sealed class Input
        {
            public required DashboardProjectDto Project { get; init; }
            /// <summary>Categories of the DAO's documents; null when the dossier rules (v2) are off.</summary>
            public IReadOnlySet<DocumentCategory>? Documents { get; init; }
            /// <summary>The project's market milestone events, newest first.</summary>
            public IReadOnlyList<MarketEvent> MarketEvents { get; init; } = [];
            /// <summary>Per market: its lots' awarded amounts, or estimates where nothing is awarded (milestone-utils getMarketBudget).</summary>
            public IReadOnlyDictionary<string, decimal> MarketBudgets { get; init; } = new Dictionary<string, decimal>();
            /// <summary>Roles that no active user with access to the dossier holds; null when not computed.</summary>
            public IReadOnlyCollection<string>? RolesWithoutActor { get; init; }
            /// <summary>
            /// Who holds the dossier and since when (DossierHoldService): the wait alerts follow it (working days, the
            /// stage's thresholds, nothing during the legal bid window). Null: the older rule (calendar days since the
            /// latest activity, LongWaitDays / StalledDays).
            /// </summary>
            public FollowUpDto? FollowUp { get; init; }
        }

        // ---- dates: the stored values are read as the web reads them (wall clock, calendar day)

        private static DateTime? Day(DateTime value) => value == default ? null : value.Date;

        /// <summary>An event's date: the action date entered, else when it was recorded (task-inbox.ts lastActivity).</summary>
        public static DateTime EventDay(DateTime actionDate, DateTime timestamp) => Day(actionDate) ?? timestamp.Date;

        public static string DaysText(int days) => days == 1 ? "1 jour" : $"{days} jours";

        /// <summary>Today in Morocco: the date the users' calendars show.</summary>
        public static DateTime Today(DateTime utcNow)
        {
            foreach (var id in new[] { "Africa/Casablanca", "Morocco Standard Time" })
            {
                try { return TimeZoneInfo.ConvertTimeFromUtc(utcNow, TimeZoneInfo.FindSystemTimeZoneById(id)).Date; }
                catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException) { }
            }
            return utcNow.Date;
        }

        /// <summary>The dossier's latest event, an author saving their draft aside (task-inbox.ts lastActivity).</summary>
        public static DateTime? LastActivity(IEnumerable<DashboardHistoryDto> history)
        {
            DateTime? latest = null;
            foreach (var h in history)
            {
                if (h.Action == "DAO_DRAFT_SAVED") continue;
                var at = Day(h.ActionDate) is null ? h.Timestamp : h.ActionDate;
                if (latest == null || at > latest) latest = at;
            }
            return latest;
        }

        /// <summary>The SB's latest verdict on the estimation is a reserve (task-inbox.ts, READY_FOR_PUBLICATION note).</summary>
        public static bool SbReserve(IEnumerable<DashboardHistoryDto> history)
        {
            string? action = null;
            var at = DateTime.MinValue;
            foreach (var h in history)
            {
                if (h.Action is not ("DAO_ESTIMATION_VALIDATED_SB" or "DAO_ESTIMATION_REJECTED_SB")) continue;
                var date = Day(h.ActionDate) is null ? h.Timestamp : h.ActionDate;
                if (action == null || date >= at) { action = h.Action; at = date; }
            }
            return action == "DAO_ESTIMATION_REJECTED_SB";
        }

        // ---- the "Échéancier" schedule (project-timeline.ts buildProjectSchedule)

        /// <summary>Status: "not_required", "done", "overdue" or "upcoming". Days: late/early, overdue or left.</summary>
        public sealed record Milestone(string Label, DateTime? Planned, DateTime? Actual, string Status, int? Days);

        public sealed record Track(string? MarketId, string Label, IReadOnlyList<Milestone> Milestones);

        /// <summary>The launch date the schedule starts from: the CE's validation date, else the planned launch (launch-date.ts).</summary>
        public static DateTime? LaunchDate(DashboardProjectDto p)
        {
            var ce = p.History.Where(h => h.Action.Contains("DAO_VALIDATED_CE")).OrderByDescending(h => h.Timestamp).FirstOrDefault();
            if (ce != null && Day(ce.ActionDate) is { } fromCe) return fromCe;
            return Day(p.Dao.ExpectedLaunchDate);
        }

        private static Milestone WithStatus(string label, DateTime? planned, DateTime? actual, DateTime today)
        {
            if (planned == null) return new(label, null, actual, "not_required", null);
            if (actual != null) return new(label, planned, actual, "done", (actual.Value - planned.Value).Days);
            var left = (planned.Value - today).Days;
            return left < 0 ? new(label, planned, null, "overdue", -left) : new(label, planned, null, "upcoming", left);
        }

        // processTimelineSteps: a milestone reached early or late shifts the following ones by as much
        private static (List<Milestone> Items, int FinalDelay) Process(
            IEnumerable<(string Label, DateTime? Planned, DateTime? Actual)> steps, int initialDelay, DateTime today)
        {
            var delay = initialDelay;
            var items = new List<Milestone>();
            foreach (var (label, planned, actual) in steps)
            {
                var adjusted = planned?.AddDays(delay);
                if (actual != null && planned != null) delay = (actual.Value - planned.Value).Days;
                items.Add(WithStatus(label, adjusted, actual, today));
            }
            return (items, delay);
        }

        public static IReadOnlyList<Track> Schedule(Input input, DateTime today)
        {
            var p = input.Project;
            if (LaunchDate(p) is not { } launch) return [];

            // timeline-logic.ts calculateTimelineDates
            var opening = launch.AddDays(p.Dao.EstimatedBudget < 8_700_000m ? 21 : 40);
            var completion = opening.AddDays(20);
            DateTime? Ao(string action) => p.History.FirstOrDefault(h => h.Action.Contains(action)) is { } h ? EventDay(h.ActionDate, h.Timestamp) : null;
            var (ao, aoDelay) = Process(
            [
                ("Ouverture des plis", opening, Ao("BIDDING_CLOSED_OPENING_PLIS")),
                ("Achèvement (jugement définitif)", completion, Ao("DEFINITIVE_JUDGEMENT")),
            ], 0, today);

            var tracks = new List<Track> { new(null, "Appel d’offres", ao) };
            var index = 0;
            foreach (var market in p.Markets.Where(m => m.Stage != "CLOSED"))
            {
                index++;
                var approval = completion.AddDays(15);
                DateTime? visa = input.MarketBudgets.GetValueOrDefault(market.Id) >= 2_500_000m ? approval.AddDays(15) : null;
                var notification = visa ?? approval;
                var registration = notification.AddDays(10);
                var start = registration.AddDays(10);
                DateTime? At(string action) =>
                    input.MarketEvents.FirstOrDefault(e => e.MarketId == market.Id && e.Action.Contains(action))?.Date;
                var (items, _) = Process(
                [
                    ("Approbation", approval, At("MARKET_APPROVED_SM")),
                    ("Visa", visa, At("MARKET_VISA_SM")),
                    ("Notification de l’approbation", notification, At("APPROVAL_NOTIFIED_PROVIDER")),
                    ("Enregistrement du marché", registration, At("MARKET_HANDOVER_CONFIRMED")),
                    ("Commencement des travaux", start, At("SERVICE_ORDER_ISSUED")),
                ], aoDelay, today);
                tracks.Add(new(market.Id, $"Marché {market.Reference ?? $"n° {index} (référence à venir)"}", items));
            }
            return tracks;
        }

        // ---- alerts of one dossier, for everyone; ForViewer then keeps the viewer's

        private static string Label(DocumentCategory category) => DossierPolicy.Label(category).Replace('\'', '’');

        public static List<AlertDto> ForProject(Input input, DateTime today)
        {
            var p = input.Project;
            var alerts = new List<AlertDto>();
            if (OutOfWorkflowStages.Contains(p.Stage)) return alerts;

            var daoHref = $"/dao/{p.Id}";
            AlertDto New(string type, string category, string severity, string key, string message, IEnumerable<string> roles,
                string href, string actionLabel) => new()
                {
                    Id = $"{type}:{p.Id}{key}",
                    Type = type,
                    Category = category,
                    Severity = severity,
                    ProjectId = p.Id,
                    Reference = p.Dao.Reference,
                    Title = string.IsNullOrWhiteSpace(p.Dao.Title) ? (string.IsNullOrWhiteSpace(p.Name) ? "Sans titre" : p.Name) : p.Dao.Title,
                    Stage = p.Stage,
                    DirectionId = p.DirectionId,
                    Message = message,
                    ActorRoles = roles.Distinct().ToList(),
                    Href = href,
                    ActionLabel = actionLabel,
                };

            var sbReserve = p.Stage == "READY_FOR_PUBLICATION" && SbReserve(p.History);
            var actions = DaoFollowUp.PendingActions(p.Stage, p.Markets, p.Dao.Revisions.Count > 0, sbReserve);
            var waited = actions.Select(a => a.Role).Distinct().ToList();
            var since = LastActivity(p.History);
            int? waiting = since is { } s ? Math.Max(0, (today - s.Date).Days) : null;

            // Whose turn it is, escalating with the wait
            foreach (var action in actions)
            {
                var draft = action.Kind == "draft";
                // A turn is routine (Info, not shown: the inbox lists it, returned DAOs and SB reserves included) until
                // its wait passes the stage's thresholds: then it is « Attente longue » (Warning) or « Bloqué » (Critical)
                var minimum = Severities.Info;
                string severity;
                string? detail = action.Note;
                HoldDto? hold = null;
                if (input.FollowUp is { } followUp)
                {
                    // the holders this role acts for: its own wait, or an outside party's step it records
                    var held = followUp.Holders.Where(h => h.Party == action.Role || h.RecordedBy == action.Role).ToList();
                    // the legal bid window: nobody can act before the opening date, no alert
                    if (held.Count > 0 && held.All(h => h.Kind == DossierHold.Kinds.Legal)) continue;
                    hold = held.Where(h => h.Kind != DossierHold.Kinds.Legal).OrderByDescending(h => h.WorkingDays).FirstOrDefault();
                    severity = Worst(minimum, hold?.Level switch
                    {
                        DossierHold.Levels.Critical => Severities.Critical,
                        DossierHold.Levels.Warning => Severities.Warning,
                        _ => Severities.Info,
                    });
                    if (hold != null && hold.Party != action.Role)
                    {
                        var waitingOn = $"En attente : {hold.Label} ({hold.Step.ToLowerInvariant()})";
                        detail = detail == null ? waitingOn : $"{detail} · {waitingOn}";
                    }
                }
                else
                {
                    severity = waiting >= StalledDays && !draft ? Severities.Critical
                        : waiting >= LongWaitDays ? Severities.Warning
                        : minimum;
                }
                var alert = New(draft ? Types.DraftPending : Types.ActionPending, Categories.Action, severity, $":{action.Role}",
                    action.Action, [action.Role], daoHref, action.Kind == "correction" ? "Corriger le DAO" : "Traiter le dossier");
                alert.Detail = detail;
                if (input.FollowUp != null)
                {
                    alert.Days = hold?.WorkingDays;
                    alert.Since = hold?.Since;
                    alert.DayUnit = "ouvrés";
                    alert.HolderLabel = hold != null && hold.Party != action.Role ? hold.Label : null;
                    alert.HolderKind = hold?.Kind;
                }
                else
                {
                    alert.Days = waiting;
                    alert.Since = since;
                }
                alerts.Add(alert);
            }

            // Who can act on the launch date and on missing pieces: the ST (completes and submits) and the SM (validates,
            // returns, publishes), when they hold the dossier. The CE and the SB can do neither: their own delay is the
            // « Attente longue » of their turn. While they hold it, these alerts go to supervision only, saying where it is.
            var fixers = waited.Where(r => r is "ST" or "SM").ToList();
            var heldBy = HeldByText(input.FollowUp, waited);
            void AddressTo(AlertDto alert)
            {
                if (fixers.Count == 0 && heldBy != null)
                    alert.Detail = alert.Detail == null ? heldBy : $"{alert.Detail} {heldBy}";
                alerts.Add(alert);
            }

            // Launch: the planned date, as the /daos "En retard" filter reads it
            var expected = Day(p.Dao.ExpectedLaunchDate);
            if (expected != null && waited.Count > 0 && DaoFollowUp.NotLaunchedStages.Contains(p.Stage))
            {
                var left = (expected.Value - today).Days;
                if (DaoFollowUp.IsLaunchLate(p.Stage, expected, today))
                {
                    var alert = New(Types.LaunchLate, Categories.Overdue, -left > SlightDelayDays ? Severities.Critical : Severities.Warning,
                        "", $"Lancement prévu dépassé de {DaysText(-left)}", fixers, daoHref, "Ouvrir le dossier");
                    alert.Detail = "L’appel d’offres n’est pas encore publié.";
                    alert.DueDate = expected;
                    alert.Days = -left;
                    AddressTo(alert);
                }
                else if (left <= SoonDays)
                {
                    var alert = New(Types.LaunchSoon, Categories.Deadline, Severities.Warning, "",
                        left == 0 ? "Lancement prévu aujourd’hui" : $"Lancement prévu dans {DaysText(left)}", fixers, daoHref, "Ouvrir le dossier");
                    alert.Detail = "L’appel d’offres doit être publié d’ici là.";
                    alert.DueDate = expected;
                    alert.Days = left;
                    AddressTo(alert);
                }
            }

            // Milestones of the "Échéancier": the next one of each track still in play (the AO's while tendering and
            // awarding, each contracting market's after), late or close
            if (p.Stage is "TENDERING" or "AWARDING" or "CONTRACTING")
            {
                foreach (var track in Schedule(input, today))
                {
                    var market = track.MarketId == null ? null : p.Markets.First(m => m.Id == track.MarketId);
                    if (market == null ? p.Stage == "CONTRACTING" : market.Stage != "CONTRACTING") continue;
                    var open = track.Milestones.Where(m => m.Status is "overdue" or "upcoming").ToList();
                    if (open.Count == 0) continue;
                    var next = open[0];
                    var roles = market == null
                        ? (waited.Count > 0 ? waited : ["SM"])
                        : DaoFollowUp.PendingActions("CONTRACTING", [market], false, false).Select(a => a.Role).DefaultIfEmpty("SM").ToList();
                    var href = $"{daoHref}?tab=echeancier";
                    var key = $":{track.MarketId ?? "ao"}";
                    if (next.Status == "overdue")
                    {
                        var others = open.Count(m => m.Status == "overdue") - 1;
                        var alert = New(Types.MilestoneOverdue, Categories.Overdue,
                            next.Days > SlightDelayDays ? Severities.Critical : Severities.Warning, key,
                            $"{next.Label} : {DaysText(next.Days ?? 0)} de retard", roles, href, "Voir l’échéancier");
                        alert.MarketId = track.MarketId;
                        alert.Detail = others > 0
                            ? $"{track.Label} · {others} autre{(others > 1 ? "s" : "")} jalon{(others > 1 ? "s" : "")} dépassé{(others > 1 ? "s" : "")} ensuite"
                            : track.Label;
                        alert.DueDate = next.Planned;
                        alert.Days = next.Days;
                        alerts.Add(alert);
                    }
                    else if (next.Days <= SoonDays)
                    {
                        var alert = New(Types.MilestoneSoon, Categories.Deadline, Severities.Warning, key,
                            next.Days == 0 ? $"{next.Label} : échéance aujourd’hui" : $"{next.Label} : échéance dans {DaysText(next.Days ?? 0)}",
                            roles, href, "Voir l’échéancier");
                        alert.MarketId = track.MarketId;
                        alert.Detail = track.Label;
                        alert.DueDate = next.Planned;
                        alert.Days = next.Days;
                        alerts.Add(alert);
                    }
                }
            }

            // Documents (dossier rules v2)
            if (input.Documents is { } documents)
            {
                var dossierHref = $"{daoHref}?tab=dossier";
                if (PreparationStages.Contains(p.Stage) && waited.Count > 0)
                {
                    var missing = DossierPolicy.RequiredToSubmit.Where(c => !documents.Contains(c)).Select(Label).ToList();
                    if (missing.Count > 0)
                    {
                        // An ST's draft is expected to be incomplete: it matters once the DAO came back, or the launch
                        // is close or past. A DAO that went on to validation without them is always an anomaly.
                        var launchClose = expected != null && (expected.Value - today).Days <= SoonDays;
                        var severity = p.Stage != "ELABORATION" || p.Dao.Revisions.Count > 0 || launchClose
                            ? Severities.Warning : Severities.Info;
                        var alert = New(Types.DocumentsMissing, Categories.Document, severity, "",
                            missing.Count == 1 ? "1 pièce obligatoire manquante" : $"{missing.Count} pièces obligatoires manquantes",
                            fixers, dossierHref, fixers.Contains("ST") ? "Compléter le dossier" : "Ouvrir le dossier");
                        alert.Detail = p.Stage == "ELABORATION"
                            ? $"À joindre avant de soumettre au SM : {string.Join(", ", missing)}."
                            : $"Le dossier a été transmis sans : {string.Join(", ", missing)}.";
                        AddressTo(alert);
                    }
                }
                void Expected(string stage, DocumentCategory category, string message, string detail, string actionLabel)
                {
                    if (p.Stage != stage || documents.Contains(category)) return;
                    var alert = New(Types.DocumentExpected, Categories.Document, Severities.Info, $":{category}", message,
                        ["SM"], dossierHref, actionLabel);
                    alert.Detail = detail;
                    alerts.Add(alert);
                }
                Expected("READY_FOR_PUBLICATION", DocumentCategory.AccordDg, "Accord du DG non joint au dossier",
                    "Pièce attendue à cette étape, avant la publication.", "Ajouter l’accord");
                Expected("CONTRACTING", DocumentCategory.Marche, "Marché non joint au dossier",
                    "Pièce attendue pendant la contractualisation.", "Ajouter le marché");
            }

            // Workflow anomalies
            if (p.Stage == "CONTRACTING" && p.Markets.Count == 0)
            {
                var alert = New(Types.ContractingWithoutMarket, Categories.Workflow, Severities.Warning, "",
                    "Contractualisation sans marché", ["SM"], daoHref, "Ouvrir le dossier");
                alert.Detail = "Aucun marché n’est rattaché au dossier : personne ne peut signer ni approuver.";
                alerts.Add(alert);
            }
            foreach (var role in waited.Where(r => input.RolesWithoutActor?.Contains(r) == true))
            {
                var alert = New(Types.NoActor, Categories.Workflow, Severities.Critical, $":{role}",
                    $"Aucun utilisateur {role} ne peut agir sur ce dossier", AccessManagers, $"{daoHref}?tab=acteurs", "Voir les acteurs");
                alert.Detail = $"Le dossier attend le {role}, mais aucun compte {role} actif n’a accès à sa direction ou à sa division.";
                alerts.Add(alert);
            }

            return alerts;
        }

        /// <summary>
        /// The validator's own reading gate: required pieces they have not read in their current version at this stage.
        /// Said on their pending action when there is one (one alert per dossier), else as an alert of its own.
        /// </summary>
        public static void AddDocumentsToRead(List<AlertDto> alerts, DashboardProjectDto p, string role, IReadOnlyList<string> unread)
        {
            if (unread.Count == 0) return;
            var text = $"À lire avant de valider : {FewNames(unread)}.";
            var action = alerts.FirstOrDefault(a => a.ProjectId == p.Id && a.Type == Types.ActionPending && a.ActorRoles.Contains(role));
            if (action != null)
            {
                action.Detail = action.Detail == null ? text : $"{action.Detail} · {text}";
                return;
            }
            alerts.Add(DocumentsToRead(p, role, unread));
        }

        /// <summary>Up to three file names, then how many more: a validator can have a dozen long names to read.</summary>
        public static string FewNames(IReadOnlyList<string> names, int shown = 3) =>
            names.Count <= shown
                ? string.Join(", ", names)
                : $"{string.Join(", ", names.Take(shown))} et {names.Count - shown} autre{(names.Count - shown > 1 ? "s" : "")}";

        public static AlertDto DocumentsToRead(DashboardProjectDto p, string role, IReadOnlyList<string> unread) => new()
        {
            Id = $"{Types.DocumentsToRead}:{p.Id}:{role}",
            Type = Types.DocumentsToRead,
            Category = Categories.Document,
            Severity = Severities.Info,
            ProjectId = p.Id,
            Reference = p.Dao.Reference,
            Title = string.IsNullOrWhiteSpace(p.Dao.Title) ? "Sans titre" : p.Dao.Title,
            Stage = p.Stage,
            DirectionId = p.DirectionId,
            Message = unread.Count == 1 ? "1 pièce à lire avant de valider" : $"{unread.Count} pièces à lire avant de valider",
            Detail = FewNames(unread),
            ActorRoles = [role],
            Href = $"/dao/{p.Id}?tab=dossier",
            ActionLabel = "Lire les pièces",
        };

        private static string Worst(string a, string b) => Rank(a) <= Rank(b) ? a : b;

        /// <summary>« Le dossier est chez : Contrôleur d’État. », from the follow-up's holders (role codes without it).</summary>
        private static string? HeldByText(FollowUpDto? followUp, IReadOnlyList<string> waited)
        {
            var names = followUp?.Holders.Where(h => h.Kind != DossierHold.Kinds.Legal).Select(h => h.Label).Distinct().ToList();
            if (names == null || names.Count == 0) names = [.. waited];
            return names.Count == 0 ? null : $"Le dossier est chez : {string.Join(", ", names)}.";
        }

        // ---- per viewer

        private static int Rank(string severity) => severity switch { Severities.Critical => 0, Severities.Warning => 1, _ => 2 };

        private static int CategoryRank(string category) => category switch
        {
            Categories.Overdue => 0,
            Categories.Workflow => 1,
            Categories.Deadline => 2,
            Categories.Action => 3,
            _ => 4,
        };

        /// <summary>
        /// The alerts this role sees. An alert is what the inbox and the dossier page cannot say on their own: late
        /// (launch, milestone), blocked or waiting too long, due soon, or a workflow anomaly. Info-level alerts (routine
        /// turns, a draft's missing pieces, pieces to read, an expected piece) are never shown: the inbox and the dossier
        /// page already list them, and an alert centre made of them hid the few that matter.
        /// - ST, SM, CE, SB: those they must act on, in their scope;
        /// - Admin, Consultant: every dossier's, except drafts (they only concern their author);
        /// - FunctionalAdmin: the dossiers nobody can act on (they give the accesses);
        /// - SOR, TP: nothing, their steps are outside the app's workflow.
        /// Most urgent first: severity, the viewer's own, then late, blocked, coming up, to do, documents; longest first.
        /// </summary>
        public static List<AlertDto> ForViewer(IEnumerable<AlertDto> alerts, string? role)
        {
            var visible = new List<AlertDto>();
            foreach (var alert in alerts)
            {
                if (alert.Severity == Severities.Info) continue;
                var mine = role != null && alert.ActorRoles.Contains(role);
                var show = role switch
                {
                    "Admin" or "Consultant" => alert.Type != Types.DraftPending,
                    "FunctionalAdmin" => alert.Type == Types.NoActor,
                    "ST" or "SM" or "CE" or "SB" => mine,
                    _ => false,
                };
                if (!show) continue;
                alert.ForMe = mine;
                if (alert.Type == Types.NoActor && mine) { alert.Href = "/users"; alert.ActionLabel = "Gérer les accès"; }
                visible.Add(alert);
            }
            return [.. visible
                .OrderBy(a => Rank(a.Severity))
                .ThenByDescending(a => a.ForMe)
                .ThenBy(a => CategoryRank(a.Category))
                .ThenByDescending(a => a.Category == Categories.Deadline ? -(a.Days ?? 0) : a.Days ?? 0)
                .ThenBy(a => a.Reference ?? a.Title, StringComparer.Ordinal)];
        }
    }
}
