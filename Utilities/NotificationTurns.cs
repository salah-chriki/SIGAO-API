namespace sigao.api.Utilities
{
    /// <summary>
    /// The « À vous : … » notifications (WorkflowNotifier): each announces one step of the recipient's role. The turn is
    /// over once that step is no longer among the dossier's pending actions (DaoFollowUp, the inbox's rules): the role
    /// may still be waited on, for a later step.
    /// </summary>
    public static class NotificationTurns
    {
        public const string Prefix = "À vous";

        /// <summary>The SM's step at VALIDATION_SM (DaoFollowUp)</summary>
        public const string SmReviewStep = "Examiner le DAO";

        /// <summary>The same step under its former name, still in the notifications sent before the rename</summary>
        private const string FormerSmReviewStep = "Valider le DAO";

        /// <summary>The SM's step when the CE sent the DAO back: same pending action as a first submission (« Examiner le DAO »)</summary>
        public const string CeRemarksStep = "Examiner les remarques du CE et valider ou retourner le DAO";

        public static bool IsTurn(string? message) => message != null && message.TrimStart(':', ' ').StartsWith(Prefix, StringComparison.Ordinal);

        /// <summary>The step a turn notification announces: « À vous : Examiner le DAO — « … ». » → « Examiner le DAO — « … ». »</summary>
        private static string Step(string message)
        {
            var text = message.TrimStart(':', ' ')[Prefix.Length..].TrimStart();
            return text.StartsWith(':') ? text[1..].TrimStart() : text;
        }

        /// <summary>A turn notification whose step is no longer pending for `role` on the dossier</summary>
        public static bool IsPassed(string? message, string? role, IReadOnlyList<DaoFollowUp.PendingAction> pending)
        {
            if (role == null || !IsTurn(message)) return false;
            var step = Step(message!);
            return !pending.Any(a => a.Role == role && (step.StartsWith(a.Action, StringComparison.Ordinal)
                || ((step.StartsWith(CeRemarksStep, StringComparison.Ordinal) || step.StartsWith(FormerSmReviewStep, StringComparison.Ordinal))
                    && a.Action == SmReviewStep)));
        }

        /// <summary>
        /// Every step pending on the dossier, one per action: at contracting, each market's own SM step as well (the
        /// inbox merges several into « Faire avancer la contractualisation des marchés », a notification names one)
        /// </summary>
        public static IReadOnlyList<DaoFollowUp.PendingAction> Steps(string? stage, IReadOnlyList<DTOs.DashboardMarketDto>? markets, bool hasRevisions)
        {
            var actions = DaoFollowUp.PendingActions(stage, markets, hasRevisions, sbReserve: false).ToList();
            if (stage == "CONTRACTING")
            {
                actions.AddRange((markets ?? []).Where(m => m.Stage == "CONTRACTING").Select(DaoFollowUp.SmContractingStep)
                    .OfType<string>().Distinct().Select(step => new DaoFollowUp.PendingAction("SM", step)));
            }
            return actions;
        }
    }
}
