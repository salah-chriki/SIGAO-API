public class Division : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Abbreviation { get; set; } = string.Empty;
    public string? DirectionId { get; set; } = string.Empty;
    public Direction? Direction { get; set; }
    public string? Type { get; set; } = string.Empty;
    public ICollection<User> Users { get; set; } = new List<User>();
}
