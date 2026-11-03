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
                if (role != "SM") return $"Le rôle {role} ne peut pas publier, transmettre ni signer le DAO.";

            var existingLots = existing.Lots.ToDictionary(l => l.Id);
            var incomingLots = dao.Lots ?? new List<LotDto>();

            // bids and awards: Service Marché
            foreach (var lot in incomingLots)
            {
                if (!existingLots.TryGetValue(lot.Id ?? "", out var was)) continue;
                if (lot.AwardedBidId != was.AwardedBidId && role != "SM")
                    return $"Le rôle {role} ne peut pas attribuer un lot.";
                var wasBids = was.Bids.Select(b => b.Id).ToHashSet();
                var addedBids = (lot.Bids ?? new List<BidDto>()).Any(b => string.IsNullOrEmpty(b.Id) || !wasBids.Contains(b.Id));
                var removedBids = wasBids.Any(id => !(lot.Bids ?? new List<BidDto>()).Any(b => b.Id == id));
                if ((addedBids || removedBids) && role != "SM")
                    return $"Le rôle {role} ne peut pas enregistrer ni retirer d'offres.";
            }

            // markets: created by the SM (award), then stage and contract fields by their owner
            var markets = incoming.Markets ?? new List<MarketDto>();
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
