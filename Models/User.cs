public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string DirectionId { get; set; } = string.Empty;
    public Direction? Direction { get; set; }
    public string DivisionId { get; set; } = string.Empty;
    public Division? Division { get; set; }
}