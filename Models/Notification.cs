using sigao.api.Models;

public class Notification : BaseEntity
{
    public string? UserId { get; set; } = string.Empty;
    public User? User { get; set; }
    public string? ActorId { get; set; } = string.Empty;
    public User? Actor { get; set; }
    public string? ProjectId { get; set; } = string.Empty;
    public Project? Project { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
}
  