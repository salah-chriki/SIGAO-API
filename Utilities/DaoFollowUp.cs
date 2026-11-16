using sigao.api.DTOs;

namespace sigao.api.Utilities
{
    // The /daos follow-up filters: phases, whose turn it is, late launches. The role rules are the ones of the web's
    // task inbox (SIGAO-3 src/lib/task-inbox.ts, rulesFor / smContractingStep), so the list, the inbox and the admin
    // queue agree; change both together. The workflow ends at contractualisation: later stages wait on nobody here.
    public static class DaoFollowUp
    {
        // Phase ids, sent in the stage filter in place of a stage; distinct from every stage name
        public const string PhasePreparation = "PHASE_PREPARATION";
        public const string PhasePassation = "PHASE_PASSATION";

        // The phases every dossier page shows (SIGAO-3 lib/lifecycle-phases.ts PHASES): one definition for the stage
        // tracker, the /daos phase filter and the alerts. Préparation runs until the DAO is published (« Prêt pour
        // publication » included: it is not out yet); Passation from the call for bids to contractualisation.
        public static readonly IReadOnlyDictionary<string, string[]> PhaseStages = new Dictionary<string, string[]>
        {
            [PhasePreparation] = ["ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION"],
            [PhasePassation] = ["TENDERING", "AWARDING", "CONTRACTING"],
        };

        // Before these stages are left behind, the AO is not launched yet: a planned launch date in the past is late
        public static readonly string[] NotLaunchedStages =
            ["ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION"];

        // Situation filter values
        public const string SituationLate = "late";
        public const string SituationCorrection = "correction";
        // Returned for corrections at least twice over its life (StageTransitions, kind return)
        public const string SituationRework = "rework";
        public const int ReworkReturns = 2;

        // The stage filter: no filter, a stage, or a phase (one of its stages)
        public static bool AcceptsStage(string? filter, string? stage)
        {
            if (PageRequest.IsAny(filter)) return true;
            var value = filter!.Trim();
            return PhaseStages.TryGetValue(value, out var stages) ? stages.Contains(stage) : stage == value;
        }

        // Planned launch before today and the AO still not launched
        public static bool IsLaunchLate(string? stage, DateTime? expectedLaunchDate, DateTime today) =>
            expectedLaunchDate is { } date && date != default && date.Date < today.Date && NotLaunchedStages.Contains(stage);

        // Back with the ST after remarks from the SM, CE or SB (task-inbox: "Corriger le DAO retourné")
        public static bool IsReturnedForCorrection(string? stage, bool hasRevisions) => stage == "ELABORATION" && hasRevisions;

        // The roles the dossier waits on. `markets`: the DAO's markets (only read at CONTRACTING).
        public static IReadOnlyList<string> RolesWaitedOn(string? stage, IReadOnlyList<DashboardMarketDto>? markets)
        {
            switch (stage)
            {
                case "ELABORATION": return ["ST"];
                case "VALIDATION_SM": return ["SM"];
                case "VALIDATION_CE": return ["CE"];
                case "VALIDATION_ESTIMATION_SB": return ["SB"];
                case "READY_FOR_PUBLICATION":
                case "TENDERING":
                case "AWARDING": return ["SM"];
                case "CONTRACTING":
                    {
                        var contracting = (markets ?? []).Where(m => m.Stage == "CONTRACTING").ToList();
                        var roles = new List<string>();
                        if (contracting.Any(m => !m.Contract.SignedByST)) roles.Add("ST");
                        if (contracting.Any(m => m.Contract.SignedByHolder == true && m.Contract.SignedByST
                                && m.Contract.MarketApproved == true && m.Contract.BudgetApproved != true))
                        {
                            roles.Add("SB");
                        }

                        if (contracting.Any(SmHasContractingStep)) roles.Add("SM");
                        return roles;
                    }
                default: return [];
            }
        }

        // smContractingStep in task-inbox.ts: the SM has a step unless the market waits on the ST's signature or on the
        // SB's budget engagement (every later step, up to the service order, is the SM's)
        private static bool SmHasContractingStep(DashboardMarketDto market) => SmContractingStep(market) != null;

        // From this awarded amount (MAD) the SM must put a visa on the market (task-inbox.ts VISA_THRESHOLD)
        public const decimal VisaThreshold = 1_000_000m;

        // smContractingStep in task-inbox.ts, same wording: the SM's next contracting step on a market, null when the
        // market waits on the ST's signature or the SB's engagement
        public static string? SmContractingStep(DashboardMarketDto market)
        {
            var c = market.Contract;
            if (c.SignedByHolder != true) return "Enregistrer la signature du titulaire";
            if (!c.SignedByST) return null;
            if (c.MarketApproved != true) return "Approuver le marché";
            if (c.BudgetApproved != true) return null;
            if (market.AwardedAmount >= VisaThreshold && c.MarketVisa != true) return "Viser le marché";
            if (c.ApprovalNotified != true) return "Notifier l’approbation au titulaire";
            if (c.PrestataireSigned != true) return "Confirmer la remise du marché au titulaire";
            if (string.IsNullOrEmpty(c.FinalGuaranteeUrl)) return "Confirmer la caution définitive";
            return "Notifier l’ordre de service";
        }

        // One pending action. Kind: "action", "correction" (back with remarks) or "draft" (not submitted yet).
        public sealed record PendingAction(string Role, string Action, string Kind = "action", string? Note = null);

        // rulesFor in task-inbox.ts, same roles, wording and order (the SOR / TP payment reviews are out of the
        // workflow and not persisted by the API). `sbReserve`: the SB's latest verdict on the estimation is a reserve.
        public static IReadOnlyList<PendingAction> PendingActions(string? stage, IReadOnlyList<DashboardMarketDto>? markets,
            bool hasRevisions, bool sbReserve)
        {
            switch (stage)
            {
                case "ELABORATION":
                    return hasRevisions
                        ? new[] { new PendingAction("ST", "Corriger le DAO retourné", "correction") }
                        : [new PendingAction("ST", "Compléter et soumettre le brouillon", "draft")];
                case "VALIDATION_SM": return [new PendingAction("SM", "Examiner le DAO")];
                case "VALIDATION_CE": return [new PendingAction("CE", "Examiner et valider le DAO")];
                case "VALIDATION_ESTIMATION_SB": return [new PendingAction("SB", "Valider l’estimation")];
                case "READY_FOR_PUBLICATION":
                    return
                    [
                        new PendingAction("SM", "Signer, publier et transmettre l’appel d’offres",
                            Note: sbReserve ? "Réserve du SB sur l’estimation" : null),
                    ];
                case "TENDERING": return [new PendingAction("SM", "Clôturer l’appel d’offres et passer à l’attribution")];
                case "AWARDING": return [new PendingAction("SM", "Attribuer les lots")];
                case "CONTRACTING":
                    {
                        var contracting = (markets ?? []).Where(m => m.Stage == "CONTRACTING").ToList();
                        var actions = new List<PendingAction>();
                        if (contracting.Any(m => !m.Contract.SignedByST))
                            actions.Add(new PendingAction("ST", "Signer le(s) contrat(s) (signature technique)"));
                        if (contracting.Any(m => m.Contract.SignedByHolder == true && m.Contract.SignedByST
                                && m.Contract.MarketApproved == true && m.Contract.BudgetApproved != true))
                        {
                            actions.Add(new PendingAction("SB", "Approuver l’engagement budgétaire"));
                        }

                        var smSteps = contracting.Select(SmContractingStep).OfType<string>().ToList();
                        if (smSteps.Count > 0)
                        {
                            var distinct = smSteps.Distinct().ToList();
                            actions.Add(new PendingAction("SM",
                                distinct.Count == 1 ? distinct[0] : "Faire avancer la contractualisation des marchés",
                                Note: distinct.Count > 1 ? string.Join(" · ", distinct)
                                    : smSteps.Count > 1 ? $"{smSteps.Count} marchés concernés" : null));
                        }
                        return actions;
                    }
                default: return [];
            }
        }
    }
}
