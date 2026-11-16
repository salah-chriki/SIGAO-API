namespace sigao.api.Services
{
    /// <summary>
    /// "Documents du DAO" v2 rules in one place (ux-audit/documents-du-dao-phase3-metrics-policy.md §3). The same
    /// tables live in SIGAO-3/src/lib/document-categories.ts and document-policy.ts: change both together.
    /// Applied only when DocumentManagement:DossierV2Enabled is on.
    /// </summary>
    public static class DossierPolicy
    {
        /// <summary>Pieces that must be present before the ST submits the DAO to the SM (decision 4 adds the note).
        /// Hypothesis until the decree article is known.</summary>
        public static readonly DocumentCategory[] RequiredToSubmit =
        [
            DocumentCategory.AvisDeLAppelDOffre,
            DocumentCategory.Rc,
            DocumentCategory.Cps,
            DocumentCategory.NoteDePresentation,
        ];

        /// <summary>Pieces a validator must have read (current file version) before moving the DAO on.</summary>
        public static readonly DocumentCategory[] RequiredToRead = RequiredToSubmit;

        /// <summary>The forward moves that need the reads above, by the stage they leave.</summary>
        private static readonly (string From, string To)[] ReadGatedMoves =
        [
            ("VALIDATION_SM", "VALIDATION_CE"),
            ("VALIDATION_CE", "VALIDATION_ESTIMATION_SB"),
            ("VALIDATION_CE", "READY_FOR_PUBLICATION"),
            ("VALIDATION_ESTIMATION_SB", "READY_FOR_PUBLICATION"),
        ];

        /// <summary>
        /// Who may add, edit, replace or delete documents at each stage (audit phase 1-2, §1a). The finer conditions
        /// of CONTRACTING (ST only while a market awaits its signature, SB only while a budget approval is pending)
        /// and LIQUIDATION (SOR / TP only while the file is "en examen" with them) stay in the views: the server
        /// allows the role at the stage. Admin is read-only on the DAO page but keeps its API override.
        /// </summary>
        private static readonly Dictionary<string, string[]> EditorsByStage = new()
        {
            ["ELABORATION"] = ["ST"],
            ["VALIDATION_SM"] = ["SM"],
            ["VALIDATION_CE"] = ["CE"],
            ["VALIDATION_ESTIMATION_SB"] = ["SB"],
            ["READY_FOR_PUBLICATION"] = ["SM"],
            ["TENDERING"] = ["SM"],
            ["AWARDING"] = ["SM"],
            ["CONTRACTING"] = ["SM", "ST", "SB"],
            ["EXECUTION"] = ["ST"],
            ["RECEPTION"] = ["ST"],
            ["LIQUIDATION"] = ["ST", "SM", "SOR", "TP"],
            ["CLOSED"] = ["ST"], // unchanged on purpose: the DAO-page work (P5) decides CLOSED
        };

        public static bool CanEdit(string? role, string stage) =>
            role == "Admin" || (role != null && EditorsByStage.TryGetValue(stage, out var roles) && roles.Contains(role));

        public static string EditRefusal(string? role, string stage) =>
            $"À l'étape {stage}, le rôle {role ?? "inconnu"} ne peut pas modifier les documents du DAO.";

        public static bool IsSubmit(string from, string to) => from == "ELABORATION" && to == "VALIDATION_SM";

        public static bool NeedsReads(string from, string to) => ReadGatedMoves.Contains((from, to));

        /// <summary>
        /// Per-version reviews (step 3, decision 1): who decides at each review stage and on which pieces. The SM and the
        /// CE review every piece; the SB only the pieces that carry the estimation (assumption: the CPS, with its
        /// bordereau des prix, and the note de présentation). A piece outside RequiredToRead may be reviewed but is never
        /// required to be.
        /// </summary>
        private static readonly Dictionary<string, (string Role, DocumentCategory[]? Only)> ReviewStages = new()
        {
            ["VALIDATION_SM"] = ("SM", null),
            ["VALIDATION_CE"] = ("CE", null),
            ["VALIDATION_ESTIMATION_SB"] = ("SB", [DocumentCategory.Cps, DocumentCategory.NoteDePresentation]),
        };

        public static bool IsReviewStage(string stage) => ReviewStages.ContainsKey(stage);

        /// <summary>
        /// Past contractualisation, where the app's workflow ends (step 4): the dossier is archived and its documents are
        /// frozen for everyone, Admin included.
        /// </summary>
        private static readonly HashSet<string> FrozenStages = ["EXECUTION", "RECEPTION", "LIQUIDATION", "CLOSED"];

        public static bool IsFrozenStage(string stage) => FrozenStages.Contains(stage);

        public const string FrozenRefusal = "Le dossier est archivé : ses documents ne peuvent plus être modifiés.";

        public static string? ReviewerRole(string stage) => ReviewStages.TryGetValue(stage, out var r) ? r.Role : null;

        public static bool IsReviewedAt(string stage, DocumentCategory category) =>
            ReviewStages.TryGetValue(stage, out var r) && (r.Only == null || r.Only.Contains(category));

        /// <summary>The pieces that need a decision before the reviewer moves the DAO on (when reviews are required).</summary>
        public static bool IsReviewRequiredAt(string stage, DocumentCategory category) =>
            IsReviewedAt(stage, category) && RequiredToRead.Contains(category);

        public static string Label(DocumentCategory c) => c switch
        {
            DocumentCategory.Cps => "CPS",
            DocumentCategory.Rc => "RC",
            DocumentCategory.NoteDePresentation => "Note de présentation",
            DocumentCategory.AvisDeLAppelDOffre => "Avis de l'appel d'offres",
            DocumentCategory.Marche => "Marché",
            DocumentCategory.Os => "OS",
            DocumentCategory.AccordDg => "Accord du DG",
            _ => "Autre",
        };
    }

    /// <summary>A stage change refused because the dossier isn't ready (pieces missing, or not read). Answered with 409.</summary>
    public class DossierGateException(string code, string message, IReadOnlyList<string> items) : Exception(message)
    {
        public string Code { get; } = code;
        public IReadOnlyList<string> Items { get; } = items;
    }
}
