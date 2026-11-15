using sigao.api.DTOs;

namespace sigao.api.Utilities
{
    /// <summary>
    /// The /daos list's column sort (GET /projects/summary?sort=). A key, "-" first for descending. Rows without a
    /// value (no reference, no planned launch, no recorded activity) always come last, whatever the direction, so a
    /// sort never opens on a page of blanks. Ties keep the default order (newest first), so paging is stable.
    /// Unknown keys are ignored: the list keeps its default order.
    /// </summary>
    public static class SummarySort
    {
        // The workflow's stage order (SIGAO-3 lib/organization STAGES)
        private static readonly string[] StageOrder =
        [
            "ELABORATION", "VALIDATION_SM", "VALIDATION_CE", "VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION",
            "TENDERING", "AWARDING", "CONTRACTING", "EXECUTION", "RECEPTION", "LIQUIDATION", "CLOSED",
        ];

        // "arrivee": the day the dossier reached its current stage; "age": the start of its treatment (oldest first = longest)
        public static readonly string[] Keys = ["reference", "titre", "etape", "attente", "arrivee", "age", "lancement", "budget", "creation"];

        /// <summary>The key and direction, or null for the default order</summary>
        public static (string Key, bool Descending)? Parse(string? sort)
        {
            if (string.IsNullOrWhiteSpace(sort)) return null;
            var value = sort.Trim().ToLowerInvariant();
            var descending = value.StartsWith('-');
            var key = value.TrimStart('-', '+');
            return Keys.Contains(key) ? (key, descending) : null;
        }

        /// <summary>
        /// The rows in the requested order. `rows` must be in the default order (newest first); `lastActivity` is only
        /// read for "attente" (oldest activity first = waiting longest).
        /// </summary>
        public static List<ProjectSummaryRow> Apply(
            List<ProjectSummaryRow> rows, string? sort, IReadOnlyDictionary<string, DateTime>? lastActivity = null)
        {
            var parsed = Parse(sort);
            if (parsed == null) return rows;
            var (key, descending) = parsed.Value;
            var indexed = rows.Select((row, index) => (row, index)).ToList();

            IComparable? KeyOf(ProjectSummaryRow r) => key switch
            {
                "reference" => string.IsNullOrWhiteSpace(r.DaoReference) ? null : ReferenceKey(r.DaoReference),
                "titre" => SearchText.Normalize(r.DaoTitle ?? string.Empty) is { Length: > 0 } t ? t : null,
                "etape" => Array.IndexOf(StageOrder, r.DaoStage) is >= 0 and var i ? i : null,
                "attente" or "arrivee" or "age" => lastActivity != null && lastActivity.TryGetValue(r.Id, out var at) ? at : null,
                "lancement" => r.DaoExpectedLaunchDate is { } d && d != default ? d : null,
                "budget" => r.DaoId != null ? r.LotBudgets.Sum() : null,
                "creation" => r.CreatedAt,
                _ => null,
            };

            var withValue = indexed.Select(x => (x.row, x.index, value: KeyOf(x.row))).ToList();
            var present = withValue.Where(x => x.value != null);
            var ordered = descending
                ? present.OrderByDescending(x => x.value).ThenBy(x => x.index)
                : present.OrderBy(x => x.value).ThenBy(x => x.index);
            return ordered.Concat(withValue.Where(x => x.value == null).OrderBy(x => x.index)).Select(x => x.row).ToList();
        }

        // "12/2026" sorts by year, then number (not as text, where "12/2025" > "100/2025"); other formats as text
        private static string ReferenceKey(string reference)
        {
            var parts = reference.Trim().Split('/');
            if (parts.Length == 2 && int.TryParse(parts[0], out var number) && int.TryParse(parts[1], out var year))
                return $"{year:D4}-{number:D6}";
            return $"~{reference.Trim().ToLowerInvariant()}";
        }
    }
}
