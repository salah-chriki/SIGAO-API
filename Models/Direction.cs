using System.Collections.Generic;

public class Direction : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Abbreviation { get; set; } = string.Empty;

    public ICollection<Division> Divisions { get; set; } = new List<Division>();
    public ICollection<User> Users { get; set; } = new List<User>();
} 