using System.ComponentModel.DataAnnotations.Schema;

public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    [ForeignKey("Direction")]
    public string DirectionId { get; set; } = string.Empty;
    public Direction? Direction { get; set; }

    [ForeignKey("Division")]
    public string? DivisionId { get; set; }
    public Division? Division { get; set; }
} 