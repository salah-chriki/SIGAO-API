using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

public class Division : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Abbreviation { get; set; } = string.Empty;

    [ForeignKey("Direction")]
    public string DirectionId { get; set; } = string.Empty;
    public Direction? Direction { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();
} 