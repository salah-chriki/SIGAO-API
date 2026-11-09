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

        public static readonly IReadOnlyDictionary<string, string[]> PhaseStages = new Dictionary<string, string[]>
        {
            [PhasePreparation] = new[] { "ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB" },
            [PhasePassation] = new[] { "READY_FOR_PUBLICATION", "TENDERING", "AWARDING" },
        };

        // Before these stages are left behind, the AO is not launched yet: a planned launch date in the past is late
        private static readonly string[] NotLaunchedStages =
            { "ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION" };

        // Situation filter values
        public const string SituationLate = "late";
        public const string SituationCorrection = "correction";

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
                case "ELABORATION": return new[] { "ST" };
                case "VALIDATION_SM": return new[] { "SM" };
                case "VALIDATION_CE": return new[] { "CE" };
                case "VALIDATION_ESTIMATION_SB": return new[] { "SB" };
                case "READY_FOR_PUBLICATION":
                case "TENDERING":
                case "AWARDING": return new[] { "SM" };
                case "CONTRACTING":
                {
                    var contracting = (markets ?? Array.Empty<DashboardMarketDto>()).Where(m => m.Stage == "CONTRACTING").ToList();
                    var roles = new List<string>();
                    if (contracting.Any(m => !m.Contract.SignedByST)) roles.Add("ST");
                    if (contracting.Any(m => m.Contract.SignedByHolder == true && m.Contract.SignedByST
                            && m.Contract.MarketApproved == true && m.Contract.BudgetApproved != true))
                        roles.Add("SB");
                    if (contracting.Any(SmHasContractingStep)) roles.Add("SM");
                    return roles;
                }
                default: return Array.Empty<string>();
            }
        }

        // smContractingStep in task-inbox.ts: the SM has a step unless the market waits on the ST's signature or on the
        // SB's budget engagement (every later step, up to the service order, is the SM's)
        private static bool SmHasContractingStep(DashboardMarketDto market)
        {
            var c = market.Contract;
            if (c.SignedByHolder != true) return true;
            if (!c.SignedByST) return false;
            if (c.MarketApproved != true) return true;
            return c.BudgetApproved == true;
        }
    }
}
