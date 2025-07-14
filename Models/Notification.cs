public class Notification : BaseEntity
{
    public string UserId { get; set; }= string.Empty;

    public User? User { get; set; }

    public string ActorName { get; set; }= string.Empty;

    public string ActorRole { get; set; }= string.Empty;

    public string ProjectId { get; set; }= string.Empty;

    public Project Project { get; set; }= new Project();

    public string ProjectName { get; set; }= string.Empty;

    public string Message { get; set; }= string.Empty;

    public bool IsRead { get; set; }
} 