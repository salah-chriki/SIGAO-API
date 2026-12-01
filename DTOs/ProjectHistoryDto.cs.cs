namespace sigao.api.DTOs
{
    public class ProjectHistoryDto
    {
        public string Id { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public DateTime ActionDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string ProjectId { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public string? MarketId { get; set; }
    }
}
