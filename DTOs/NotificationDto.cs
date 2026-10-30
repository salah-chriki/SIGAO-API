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
    }
}
