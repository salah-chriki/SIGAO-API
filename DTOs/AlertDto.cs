namespace sigao.api.DTOs
{
    // One alert of the alert centre (GET /api/alerts): a state of a dossier that needs someone to act, computed from the
    // dossier each time it is asked for, so it disappears on its own once the dossier has moved on. Rules in
    // Utilities/AlertRules.cs; the web reads these as they are (SIGAO-3 src/lib/alerts.ts).
    public class AlertDto
    {
        // Stable while the condition lasts: type, project and, when it applies, market or role
        public string Id { get; set; } = string.Empty;
        // AlertRules.Types
        public string Type { get; set; } = string.Empty;
        // "action" | "overdue" | "deadline" | "document" | "workflow"
        public string Category { get; set; } = string.Empty;
        // "critical" | "warning" | "info"
        public string Severity { get; set; } = string.Empty;

        public string ProjectId { get; set; } = string.Empty;
        public string? MarketId { get; set; }
        public string? Reference { get; set; }
        // The dossier's title
        public string Title { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        public string DirectionId { get; set; } = string.Empty;

        // What is wrong, in one short sentence
        public string Message { get; set; } = string.Empty;
        // Context: what is missing, which market, what comes next
        public string? Detail { get; set; }
        // The roles that can resolve it
        public List<string> ActorRoles { get; set; } = [];
        // The viewer is one of the people who must act (false for supervision)
        public bool ForMe { get; set; }
        // Where to act, and the button's label
        public string Href { get; set; } = string.Empty;
        public string ActionLabel { get; set; } = string.Empty;

        // The date it was due (deadline / overdue alerts)
        public DateTime? DueDate { get; set; }
        // Days late (overdue), days left (deadline) or days waiting (action)
        public int? Days { get; set; }
        // When the dossier last moved (action alerts)
        public DateTime? Since { get; set; }
        /// <summary>« ouvrés » when Days counts working days (waits), « calendaires » for dates and legal periods.</summary>
        public string? DayUnit { get; set; }
        /// <summary>Who really holds the dossier for this alert when it is not the role that records it (Titulaire, Commission…).</summary>
        public string? HolderLabel { get; set; }
        /// <summary>service, outside or legal (Utilities/DossierHold).</summary>
        public string? HolderKind { get; set; }
    }

    public class AlertsResponse
    {
        public DateTime GeneratedAt { get; set; }
        public List<AlertDto> Alerts { get; set; } = [];
        // The alerts shown to people (severity other than "info"), all of them even when Alerts is cut to ?top=N
        public int? Total { get; set; }
        public int? CriticalCount { get; set; }
    }
}
