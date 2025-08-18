namespace sigao.api.Models
{
    public class UserProjectAccess : BaseEntity
    {
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }
        
        // If DirectionId is set but DivisionId is null, it's direction-level access
        // If both DirectionId and DivisionId are set, it's division-level access
        public string? DirectionId { get; set; }
        public Direction? Direction { get; set; }
        public string? DivisionId { get; set; }
        public Division? Division { get; set; }
    }
}