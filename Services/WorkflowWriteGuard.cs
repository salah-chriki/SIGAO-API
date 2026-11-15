using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Services
{
    /// <summary>The caller's role may not make this change to the dossier (audit SEC-10). Answered with 403.</summary>
    public class WorkflowPermissionException : Exception
    {
        public WorkflowPermissionException(string message) : base(message) { }
    }

    /// <summary>
    /// Server-side role rules for PATCH /api/projects/{id}. Until now the workflow was enforced only by the role
    /// views, so any role in a project's scope could set any stage, award a bid or sign a contract by calling the API.
    /// The rules below are the ones the views and the characterization walk (ProjectWorkflowTests) already follow:
    /// who sets which stage, who records bids and awards, who signs which part of a contract. Admin is unrestricted.
    /// Only changes are checked: a body that repeats the stored value is always accepted.
    /// </summary>
    public static class WorkflowWriteGuard
    {
        // stages a role may move a DAO to (what each role's view does)
        private static readonly Dictionary<string, string[]> StageTargets = new()
        {
            ["ST"] = ["ELABORATION", "VALIDATION_SM", "EXECUTION", "RECEPTION", "LIQUIDATION", "CLOSED"],
            ["SM"] = ["ELABORATION", "VALIDATION_CE", "TENDERING", "AWARDING", "CONTRACTING", "EXECUTION", "LIQUIDATION", "CLOSED"],
            ["CE"] = ["VALIDATION_ESTIMATION_SB", "VALIDATION_SM"],
            ["SB"] = ["READY_FOR_PUBLICATION"],
        };

        // who writes each contract field; every other contract field belongs to the SM
        private static readonly Dictionary<string, string> ContractFieldOwner = new()
        {
            [nameof(ContractDto.SignedByST)] = "ST",
            [nameof(ContractDto.BudgetApproved)] = "SB",
        };

        public static string? Violation(string? role, Dao existing, IReadOnlyCollection<Market> existingMarkets, ProjectDto incoming)
        {
            if (role == "Admin") return null;
            role ??= "";
            var dao = incoming.Dao;
            if (dao == null) return null;

            if (dao.Stage != existing.Stage && !(StageTargets.TryGetValue(role, out var targets) && targets.Contains(dao.Stage)))
                return $"Le rôle {role} ne peut pas faire passer ce dossier à l'étape {dao.Stage}.";

            if (Changed(dao.IsPublished, existing.IsPublished) || Changed(dao.CommissionTransmission, existing.CommissionTransmission)
                || Changed(dao.DaoSigned, existing.DaoSigned))
            {
                if (role != "SM") return $"Le rôle {role} ne peut pas publier, transmettre ni signer le DAO.";
            }

            var existingLots = existing.Lots.ToDictionary(l => l.Id);
            var incomingLots = dao.Lots ?? [];

            // bids and awards: Service Marché
            foreach (var lot in incomingLots)
            {
                if (!existingLots.TryGetValue(lot.Id ?? "", out var was)) continue;
                if (lot.AwardedBidId != was.AwardedBidId && role != "SM")
                    return $"Le rôle {role} ne peut pas attribuer un lot.";
                var wasBids = was.Bids.Select(b => b.Id).ToHashSet();
                var addedBids = (lot.Bids ?? []).Any(b => string.IsNullOrEmpty(b.Id) || !wasBids.Contains(b.Id));
                var removedBids = wasBids.Any(id => !(lot.Bids ?? []).Any(b => b.Id == id));
                if ((addedBids || removedBids) && role != "SM")
                    return $"Le rôle {role} ne peut pas enregistrer ni retirer d'offres.";
            }

            // markets: created by the SM (award), then stage and contract fields by their owner
            var markets = incoming.Markets ?? [];
            var existingById = existingMarkets.ToDictionary(m => m.Id);
            foreach (var market in markets)
            {
                if (string.IsNullOrEmpty(market.Id) || !existingById.TryGetValue(market.Id, out var was))
                {
                    if (role != "SM") return $"Le rôle {role} ne peut pas créer de marché.";
                    continue;
                }
                if (market.Stage != was.Stage && role != "SM" && role != "ST")
                    return $"Le rôle {role} ne peut pas changer l'étape d'un marché.";
                if (market.Contract == null) continue;
                foreach (var field in ChangedContractFields(was.Contract, market.Contract))
                {
                    var owner = ContractFieldOwner.GetValueOrDefault(field, "SM");
                    if (role != owner) return $"Le rôle {role} ne peut pas modifier « {field} » du contrat (réservé au rôle {owner}).";
                }
            }
            return null;
        }

        // Moves each role may make, from → to. Who may set a target (StageTargets above) was not enough: an SM could
        // move a draft straight to TENDERING, skipping the CE and SB. The pairs are the ones the role views make
        // (st/sm/ce/sb-dao-view, new-award-actions) and the characterization walk follows. Stages after CONTRACTING
        // are out of the product's workflow; their legacy views keep their moves.
        private static readonly HashSet<(string Role, string From, string To)> Transitions =
        [
            ("ST", "ELABORATION", "VALIDATION_SM"),
            ("SM", "VALIDATION_SM", "ELABORATION"),
            ("SM", "VALIDATION_SM", "VALIDATION_CE"),
            ("CE", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB"),
            ("CE", "VALIDATION_CE", "VALIDATION_SM"),
            ("SB", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION"),
            ("SM", "READY_FOR_PUBLICATION", "TENDERING"),
            ("SM", "TENDERING", "AWARDING"),
            ("SM", "AWARDING", "CONTRACTING"),
            ("SM", "AWARDING", "CLOSED"), // tender declared unsuccessful
            // legacy, after contractualisation
            ("SM", "CONTRACTING", "EXECUTION"),
            ("ST", "CONTRACTING", "EXECUTION"),
            ("ST", "EXECUTION", "RECEPTION"),
            ("ST", "RECEPTION", "LIQUIDATION"),
            ("SM", "EXECUTION", "LIQUIDATION"),
            ("SM", "RECEPTION", "LIQUIDATION"),
            ("ST", "LIQUIDATION", "CLOSED"),
            ("SM", "LIQUIDATION", "CLOSED"),
        ];

        /// <summary>Milestones a dossier reaches once: a second entry would count the step twice in every duration.</summary>
        public static readonly string[] OncePerDossier =
            ["DAO_SIGNED_SM", "TENDER_PUBLISHED", "DAO_TRANSMITTED_COMMISSION", "BIDDING_CLOSED_OPENING_PLIS", "DEFINITIVE_JUDGEMENT", "PASS_TO_CONTRACTING"];

        /// <summary>Milestones each market reaches once.</summary>
        public static readonly string[] OncePerMarket =
        [
            "CONTRACT_SIGNED_ST", "MARKET_SIGNED_HOLDER", "MARKET_APPROVED_SM", "BUDGET_APPROVED", "MARKET_VISA_SM",
            "APPROVAL_NOTIFIED_PROVIDER", "MARKET_HANDOVER_CONFIRMED", "FINAL_GUARANTEE_CONFIRMED", "SERVICE_ORDER_ISSUED",
        ];

        /// <summary>
        /// A one-time milestone recorded a second time (already in the history, or twice in the same write), else null.
        /// Answered with 409 WORKFLOW_PRECONDITION; not checked for Admin, who corrects data (business-alignment phase 7).
        /// </summary>
        public static string? DuplicateMilestone(IEnumerable<(string Action, string? MarketId)> existing, IEnumerable<(string Action, string? MarketId)> added)
        {
            var seen = existing.Select(Key).Where(k => k != null).ToHashSet();
            foreach (var entry in added)
            {
                if (Key(entry) is not { } key) continue;
                if (!seen.Add(key))
                {
                    var name = entry.MarketId != null && OncePerMarket.Contains(entry.Action) ? $"{entry.Action} (marché)" : entry.Action;
                    return $"L'étape {name} est déjà enregistrée sur ce dossier : elle ne peut l'être qu'une fois.";
                }
            }
            return null;

            static string? Key((string Action, string? MarketId) e) =>
                OncePerDossier.Contains(e.Action) ? e.Action
                : OncePerMarket.Contains(e.Action) && !string.IsNullOrEmpty(e.MarketId) ? $"{e.Action}|{e.MarketId}"
                : null;
        }

        /// <summary>Whether a role may move a dossier from one stage to the other (Admin: always).</summary>
        public static bool IsAllowedTransition(string? role, string from, string to) =>
            from == to || role == "Admin" || Transitions.Contains((role ?? "", from, to));

        /// <summary>The stage change itself must be a move the role makes. Null when the body changes no stage; Admin is unrestricted.</summary>
        public static string? TransitionViolation(string? role, Dao existing, ProjectDto incoming)
        {
            var dao = incoming.Dao;
            if (dao == null || dao.Stage == existing.Stage || role == "Admin") return null;
            var from = existing.Stage;
            var to = dao.Stage;

            if (!IsAllowedTransition(role, from, to))
                return $"Passage impossible de l'étape {from} à l'étape {to} pour le rôle {role}.";
            return null;
        }

        /// <summary>Preconditions of an allowed stage change; answered with 409 WORKFLOW_PRECONDITION (not checked for Admin, who corrects data).</summary>
        public static string? PreconditionViolation(Dao existing, IReadOnlyCollection<string> existingHistoryIds, ProjectDto incoming)
        {
            var dao = incoming.Dao;
            if (dao == null || dao.Stage == existing.Stage) return null;
            var from = existing.Stage;
            var to = dao.Stage;

            if (to == "TENDERING" && (dao.DaoSigned != true || dao.IsPublished != true))
                return "L'appel d'offres doit être signé et publié avant d'être transmis à la commission.";

            if (to == "CONTRACTING")
            {
                var awarded = (dao.Lots ?? []).Any(l => !string.IsNullOrEmpty(l.AwardedBidId))
                    || existing.Lots.Any(l => !string.IsNullOrEmpty(l.AwardedBidId));
                if (!awarded) return "Aucun lot n'est attribué : la contractualisation ne peut pas commencer.";
            }

            // returns for correction carry their reason: a new remark, or a commented history entry
            var isReturn = (from == "VALIDATION_SM" && to == "ELABORATION") || (from == "VALIDATION_CE" && to == "VALIDATION_SM");
            if (isReturn)
            {
                var newRemark = (dao.Revisions ?? [])
                    .Any(r => string.IsNullOrEmpty(r.Id) && !string.IsNullOrWhiteSpace(r.Comment));
                var commentedEntry = (incoming.History ?? [])
                    .Any(h => (string.IsNullOrEmpty(h.Id) || !existingHistoryIds.Contains(h.Id)) && !string.IsNullOrWhiteSpace(h.Details));
                if (!newRemark && !commentedEntry)
                    return "Un retour pour correction doit être motivé : ajoutez vos remarques.";
            }
            return null;
        }

        /// <summary>An explicit award must name a bid of the same lot (recording a new winning bid awards it server-side).</summary>
        public static string? AwardViolation(Dao existing, ProjectDto incoming)
        {
            var existingLots = existing.Lots.ToDictionary(l => l.Id);
            foreach (var lot in incoming.Dao?.Lots ?? [])
            {
                if (string.IsNullOrEmpty(lot.AwardedBidId)) continue;
                existingLots.TryGetValue(lot.Id ?? "", out var was);
                if (was != null && was.AwardedBidId == lot.AwardedBidId) continue;
                var known = (was?.Bids.Select(b => b.Id) ?? [])
                    .Concat((lot.Bids ?? []).Select(b => b.Id).Where(id => !string.IsNullOrEmpty(id)));
                if (!known.Contains(lot.AwardedBidId))
                    return $"Lot {lot.LotNumber} : l'offre attribuée n'appartient pas à ce lot.";
            }
            return null;
        }

        private static bool Changed(bool? incoming, bool? stored) => (incoming ?? false) != (stored ?? false);

        private static IEnumerable<string> ChangedContractFields(Contract was, ContractDto now)
        {
            if ((now.Content ?? "") != (was.Content ?? "")) yield return nameof(ContractDto.Content);
            if (now.SignedByST != was.SignedByST) yield return nameof(ContractDto.SignedByST);
            if (Changed(now.SignedByHolder, was.SignedByHolder)) yield return nameof(ContractDto.SignedByHolder);
            if (now.OsNotificationDate != was.OsNotificationDate) yield return nameof(ContractDto.OsNotificationDate);
            if (now.OsEffectiveDate != was.OsEffectiveDate) yield return nameof(ContractDto.OsEffectiveDate);
            if (Changed(now.BudgetApproved, was.BudgetApproved)) yield return nameof(ContractDto.BudgetApproved);
            if (Changed(now.MarketApproved, was.MarketApproved)) yield return nameof(ContractDto.MarketApproved);
            if (Changed(now.MarketVisa, was.MarketVisa)) yield return nameof(ContractDto.MarketVisa);
            if (Changed(now.ApprovalNotified, was.ApprovalNotified)) yield return nameof(ContractDto.ApprovalNotified);
            if (Changed(now.PrestataireSigned, was.PrestataireSigned)) yield return nameof(ContractDto.PrestataireSigned);
            if ((now.FinalGuaranteeUrl ?? "") != (was.FinalGuaranteeUrl ?? "")) yield return nameof(ContractDto.FinalGuaranteeUrl);
            if ((now.ServiceOrderUrl ?? "") != (was.ServiceOrderUrl ?? "")) yield return nameof(ContractDto.ServiceOrderUrl);
        }
    }
}
