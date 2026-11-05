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
