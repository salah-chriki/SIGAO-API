namespace sigao.api.DTOs
{
    public class NotificationDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string? ActorName { get; set; } = string.Empty;
        public string? ActorRole { get; set; } = string.Empty;
        public string ActorId { get; set; } = string.Empty;

        public string ProjectId { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public string? UserRole { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        /// <summary>The dossier's stage now (not when the notification was sent)</summary>
        public string? ProjectStage { get; set; }
        /// <summary>An action was recorded on the dossier after this notification: it may no longer be current</summary>
        public bool ProjectChangedSince { get; set; }
        /// <summary>
        /// An « À vous : … » notification whose step is no longer pending for the recipient's role (NotificationTurns,
        /// the inbox's rules): the turn it announced is over. Shown as such, and left out of the unread count.
        /// </summary>
        public bool TurnPassed { get; set; }
    }

    /// <summary>GET my-notifications/feed: the latest notifications, and how many there are in all and unread</summary>
    public class NotificationFeedDto
    {
        public List<NotificationDto> Items { get; set; } = [];
        public int Total { get; set; }
        public int UnreadCount { get; set; }
    }

    /// <summary>What GET my-notifications adds to each notification about its dossier as it is now</summary>
    public record ProjectNotificationContext(string Stage, string Title, DateTime? LastRecordedAt,
        IReadOnlyList<sigao.api.Utilities.DaoFollowUp.PendingAction> Pending);
}
