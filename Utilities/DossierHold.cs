using sigao.api.DTOs;

namespace sigao.api.Utilities
{
    /// <summary>
    /// Who holds a dossier now, since when, and for how long (business-alignment plan, phase 2). The one rule behind the
    /// lists' « Chez », the dossier's status strip, the « depuis » sort and the wait alerts. Pure, unit-tested.
    ///
    /// The holder is the party that can end the wait, not only the role that clicks in SIGAO:
    /// - an ONSSA body (ST, SM, SB, and the bid commission, whose step the SM records): kind « service »;
    /// - a body outside ONSSA: the Contrôleur d'État (who acts in SIGAO), the market holder, the control body that
    ///   puts the visa: kind « outside ». For the last two the SM records the step (RecordedBy);
    /// - the legal bid window, which nobody can shorten: kind « legal », until the earliest opening date.
    ///
    /// « Since » is the start of the current wait: the move into the stage, or at contractualisation the step before
    /// it on the same market. A comment or a document read does not restart it. Service and outside waits are counted
    /// in working days, the legal window in calendar days.
    /// </summary>
    public static class DossierHold
    {
        public static class Kinds
        {
            public const string Service = "service", Outside = "outside", Legal = "legal";
        }

        public static class Parties
        {
            public const string Commission = "COMMISSION", Holder = "TITULAIRE", Control = "CONTROLE", LegalWindow = "DELAI_LEGAL";
        }

        public static class Levels
        {
            public const string Normal = "normal", Warning = "warning", Critical = "critical";
        }

        public static readonly IReadOnlyDictionary<string, string> PartyLabels = new Dictionary<string, string>
        {
            ["ST"] = "Service technique",
            ["SM"] = "Service des marchés",
            ["SB"] = "Service budget",
            ["CE"] = "Contrôleur d’État",
            [Parties.Commission] = "Commission d’appel d’offres",
            [Parties.Holder] = "Titulaire du marché",
            [Parties.Control] = "Organe de contrôle (visa)",
            [Parties.LegalWindow] = "Délai légal de remise des offres",
        };

        /// <summary>The market actions that close a contracting step: the next step's wait starts from the latest one.</summary>
        /// <summary>The market's last step SIGAO follows: its ordre de service (the market then moves to EXECUTION).</summary>
        public const string ServiceOrderAction = "SERVICE_ORDER_ISSUED";

        /// <summary>
        /// A contracting dossier whose markets have all had their ordre de service: « Contractualisé », the end of the
        /// circuit. A dossier with no market yet is not (it waits for one: an anomaly the alerts report).
        /// </summary>
        public static bool IsContracted(string stage, IReadOnlyList<DashboardMarketDto> markets) =>
            stage == "CONTRACTING" && markets.Count > 0 && markets.All(m => m.Stage != "CONTRACTING");

        public static readonly string[] ContractStepActions =
        [
            "MARKET_ESTABLISHMENT", "CONTRACT_SIGNED_ST", "MARKET_SIGNED_HOLDER", "MARKET_APPROVED_SM", "BUDGET_APPROVED",
            "BUDGET_REJECTED", "MARKET_VISA_SM", "APPROVAL_NOTIFIED_PROVIDER", "MARKET_HANDOVER_CONFIRMED", "FINAL_GUARANTEE_CONFIRMED",
        ];

        /// <summary>From this estimate (MAD) the bid window is 40 calendar days, else 21 (AlertRules.Schedule, timeline-logic.ts).</summary>
        public const decimal LongWindowBudget = 8_700_000m;
        public const int ShortWindowDays = 21, LongWindowDays = 40;

        public static int LegalWindowDays(decimal estimatedBudget) => estimatedBudget < LongWindowBudget ? ShortWindowDays : LongWindowDays;

        /// <summary>One holder of the dossier. MarketIds: the markets concerned at contractualisation.</summary>
        public sealed record Holder(string Party, string Kind, string Step, string? RecordedBy, DateTime Since, DateTime? Until,
            IReadOnlyList<string> MarketIds, bool Draft = false)
        {
            public string Label => PartyLabels.TryGetValue(Party, out var l) ? l : Party;
        }

        public sealed record MarketEvent(string MarketId, string Action, DateTime Date);

        public sealed class Input
        {
            public required string Stage { get; init; }
            /// <summary>When the dossier entered its current stage (latest move into it).</summary>
            public required DateTime StageEnteredAt { get; init; }
            public IReadOnlyList<DashboardMarketDto> Markets { get; init; } = [];
            public bool HasRevisions { get; init; }
            /// <summary>The date of the publication (TENDER_PUBLISHED), when recorded.</summary>
            public DateTime? PublishedAt { get; init; }
            public decimal EstimatedBudget { get; init; }
            public IReadOnlyList<MarketEvent> MarketEvents { get; init; } = [];
        }

        public static IReadOnlyList<Holder> Holders(Input input, DateTime today)
        {
            var since = input.StageEnteredAt;
            switch (input.Stage)
            {
                case "ELABORATION":
                    return [new("ST", Kinds.Service, input.HasRevisions ? "Corriger le DAO retourné" : "Compléter et soumettre le brouillon",
                        null, since, null, [], Draft: !input.HasRevisions)];
                case "EXAMEN_SM": return [new("SM", Kinds.Service, "Examiner le DAO", null, since, null, [])];
                case "VALIDATION_CE": return [new("CE", Kinds.Outside, "Examiner et valider le DAO", null, since, null, [])];
                case "VALIDATION_ESTIMATION_SB": return [new("SB", Kinds.Service, "Valider l’estimation", null, since, null, [])];
                case "READY_FOR_PUBLICATION": return [new("SM", Kinds.Service, "Signer, publier et transmettre l’appel d’offres", null, since, null, [])];
                case "TENDERING":
                    {
                        // the legal window runs from the publication (decision 2026-11-15); without a recorded
                        // publication, from the move into consultation
                        var published = input.PublishedAt ?? since;
                        var opening = published.Date.AddDays(LegalWindowDays(input.EstimatedBudget));
                        return today.Date < opening
                            ? [new(Parties.LegalWindow, Kinds.Legal, $"Ouverture des plis possible à partir du {opening:dd/MM/yyyy}", "SM", published, opening, [])]
                            : [new("SM", Kinds.Service, "Clôturer l’appel d’offres et passer à l’attribution", null, Max(since, opening), null, [])];
                    }
                case "AWARDING":
                    return [new(Parties.Commission, Kinds.Service, "Évaluer les offres et attribuer les lots", "SM", since, null, [])];
                case "CONTRACTING": return Contracting(input);
                default: return [];
            }
        }

        // One market's holders at contractualisation (DaoFollowUp.SmContractingStep, same order): the ST's technical
        // signature and the holder's signature run side by side, the later steps one after the other
        private static IEnumerable<(string Party, string Kind, string Step, string? RecordedBy, bool Sequential)> MarketSteps(DashboardMarketDto m)
        {
            var c = m.Contract;
            if (!c.SignedByST) yield return ("ST", Kinds.Service, "Signer le contrat (signature technique)", null, false);
            if (c.SignedByHolder != true)
            {
                yield return (Parties.Holder, Kinds.Outside, "Signer le marché", "SM", false);
                yield break;
            }
            if (!c.SignedByST) yield break;
            if (c.MarketApproved != true) { yield return ("SM", Kinds.Service, "Approuver le marché", null, true); yield break; }
            if (c.BudgetApproved != true) { yield return ("SB", Kinds.Service, "Approuver l’engagement budgétaire", null, true); yield break; }
            if (m.AwardedAmount >= DaoFollowUp.VisaThreshold && c.MarketVisa != true)
            { yield return (Parties.Control, Kinds.Outside, "Viser le marché", "SM", true); yield break; }
            if (c.ApprovalNotified != true) { yield return ("SM", Kinds.Service, "Notifier l’approbation au titulaire", null, true); yield break; }
            if (c.PrestataireSigned != true) { yield return (Parties.Holder, Kinds.Outside, "Retirer le marché approuvé", "SM", true); yield break; }
            if (string.IsNullOrEmpty(c.FinalGuaranteeUrl)) { yield return (Parties.Holder, Kinds.Outside, "Constituer la caution définitive", "SM", true); yield break; }
            yield return ("SM", Kinds.Service, "Notifier l’ordre de service", null, true);
        }

        private static List<Holder> Contracting(Input input)
        {
            var found = new List<(string Party, string Kind, string Step, string? RecordedBy, DateTime Since, string MarketId)>();
            foreach (var market in input.Markets.Where(m => m.Stage == "CONTRACTING"))
            {
                var events = input.MarketEvents.Where(e => e.MarketId == market.Id && ContractStepActions.Contains(e.Action)).ToList();
                var start = Max(input.StageEnteredAt,
                    events.Where(e => e.Action == "MARKET_ESTABLISHMENT").Select(e => (DateTime?)e.Date).DefaultIfEmpty(null).Max() ?? DateTime.MinValue);
                var lastStep = events.Count > 0 ? Max(start, events.Max(e => e.Date)) : start;
                foreach (var step in MarketSteps(market))
                    found.Add((step.Party, step.Kind, step.Step, step.RecordedBy, step.Sequential ? lastStep : start, market.Id));
            }
            // one holder per party and step: the longest wait, with every market concerned
            return [.. found
                .GroupBy(f => (f.Party, f.Step))
                .Select(g => new Holder(g.Key.Party, g.First().Kind, g.Key.Step, g.First().RecordedBy, g.Min(f => f.Since), null,
                    [.. g.Select(f => f.MarketId).Distinct()]))
                .OrderBy(h => h.Since)];
        }

        /// <summary>How long a holder has held the dossier: working days for a service or an outside body, calendar days for the legal window.</summary>
        public static (int WorkingDays, int CalendarDays) Elapsed(Holder holder, DateTime today, WorkingDays calendar) =>
            (calendar.Between(holder.Since, today), WorkingDays.CalendarDays(holder.Since, today));

        /// <summary>
        /// normal, warning (« attente longue ») or critical (« bloqué ») against the stage's thresholds in working days.
        /// The legal window is never late; a draft never goes past warning.
        /// </summary>
        public static string Level(Holder holder, int workingDays, int warningDays, int criticalDays)
        {
            if (holder.Kind == Kinds.Legal) return Levels.Normal;
            var level = workingDays >= criticalDays ? Levels.Critical : workingDays >= warningDays ? Levels.Warning : Levels.Normal;
            return holder.Draft && level == Levels.Critical ? Levels.Warning : level;
        }

        private static DateTime Max(DateTime a, DateTime b) => a >= b ? a : b;
    }
}
