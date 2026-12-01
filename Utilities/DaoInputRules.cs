using System.Globalization;
using sigao.api.DTOs;

namespace sigao.api.Utilities
{
    /// <summary>
    /// The rules a DAO's own fields must meet, the same as the client's form (SIGAO-3 src/lib/dao-form.ts
    /// getDaoFormErrors): a title of at most 200 characters, at least one lot, each with a title and an estimated
    /// amount above 0, and a priority, nature and mode from their lists. Messages in French: the client shows them.
    ///
    /// Both creation paths run them (POST projects and POST projects/with-documents, whose JSON is parsed by hand
    /// and so skipped the DTO attributes): a DAO with no lot, a 0 or negative amount or a blank title used to be
    /// stored. Text is trimmed on the way in.
    /// </summary>
    public static class DaoInputRules
    {
        public const int TitleMaxLength = 200;
        public static readonly string[] Priorities = ["Faible", "Moyenne", "Élevée"];
        public static readonly string[] Natures = ["Services", "Travaux", "Fournitures"];
        public static readonly string[] PassationModes = ["AO", "BC"];

        // decimal(18,4) holds up to 14 integer digits
        public const decimal MaxAmount = 99_999_999_999_999m;

        /// <summary>Trims the DAO's text and throws an ArgumentException listing every rule it breaks.</summary>
        public static void NormalizeAndValidateNew(Dao dao)
        {
            dao.Title = dao.Title?.Trim() ?? string.Empty;
            dao.Description = dao.Description?.Trim() ?? string.Empty;
            foreach (var lot in dao.Lots)
            {
                lot.Title = lot.Title?.Trim() ?? string.Empty;
                lot.Description = lot.Description?.Trim() ?? string.Empty;
                lot.LotNumber = lot.LotNumber?.Trim() ?? string.Empty;
            }

            var errors = new List<string>();
            if (dao.Title.Length == 0) errors.Add("Le titre de l’appel d’offres est obligatoire.");
            else if (dao.Title.Length > TitleMaxLength) errors.Add($"Le titre ne peut pas dépasser {TitleMaxLength} caractères.");

            if (dao.Lots.Count == 0) errors.Add("Le DAO doit comporter au moins un lot.");
            var index = 0;
            foreach (var lot in dao.Lots)
            {
                index++;
                var name = dao.Lots.Count == 1 ? "Lot unique" : $"Lot {(string.IsNullOrEmpty(lot.LotNumber) ? index.ToString(CultureInfo.InvariantCulture) : lot.LotNumber)}";
                if (lot.Title.Length == 0) errors.Add($"{name} : le titre est obligatoire.");
                if (lot.EstimatedBudget <= 0) errors.Add($"{name} : le montant estimé doit être supérieur à 0.");
                else if (lot.EstimatedBudget > MaxAmount) errors.Add($"{name} : le montant estimé est trop élevé.");
            }

            CheckChoice(dao.Priority, Priorities, "La priorité", errors);
            CheckChoice(dao.Nature, Natures, "La nature des travaux", errors);
            CheckChoice(dao.PassationMode, PassationModes, "Le mode de passation", errors);

            if (errors.Count > 0) throw new ArgumentException(string.Join(" ", errors));
        }

        /// <summary>
        /// For an update (PATCH projects/{id}): the rules that hold at every stage, so a workflow action on an older
        /// dossier is never blocked by data entered before them — no blank title, no negative amount, no bid of 0.
        /// </summary>
        public static void ValidateUpdate(DaoDto dao)
        {
            var errors = new List<string>();
            if (dao.Title != null && dao.Title.Trim().Length == 0) errors.Add("Le titre de l’appel d’offres est obligatoire.");
            if (dao.Title != null && dao.Title.Trim().Length > TitleMaxLength)
                errors.Add($"Le titre ne peut pas dépasser {TitleMaxLength} caractères.");
            foreach (var lot in dao.Lots ?? Enumerable.Empty<LotDto>())
            {
                if (lot.EstimatedBudget < 0) errors.Add($"Lot {lot.LotNumber} : le montant estimé ne peut pas être négatif.");
                foreach (var bid in lot.Bids ?? Enumerable.Empty<BidDto>())
                {
                    if (bid.Amount <= 0) errors.Add($"Lot {lot.LotNumber} : le montant de l’offre doit être supérieur à 0.");
                    if (string.IsNullOrWhiteSpace(bid.CompanyName)) errors.Add($"Lot {lot.LotNumber} : le nom de l’entreprise est obligatoire.");
                }
            }
            if (errors.Count > 0) throw new ArgumentException(string.Join(" ", errors.Distinct()));

            if (dao.Title != null) dao.Title = dao.Title.Trim();
            foreach (var lot in dao.Lots ?? Enumerable.Empty<LotDto>())
            {
                lot.Title = lot.Title?.Trim() ?? string.Empty;
                foreach (var bid in lot.Bids ?? Enumerable.Empty<BidDto>())
                    bid.CompanyName = bid.CompanyName.Trim();
            }
        }

        // An empty value is left to the defaults as before; a value outside the list is refused
        private static void CheckChoice(string? value, string[] allowed, string label, List<string> errors)
        {
            if (!string.IsNullOrWhiteSpace(value) && !allowed.Contains(value))
                errors.Add($"{label} « {value} » n’est pas une valeur possible ({string.Join(", ", allowed)}).");
        }
    }
}
