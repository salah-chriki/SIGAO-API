using System.ComponentModel.DataAnnotations;

namespace sigao.api.DTOs
{
    public class UserProjectAccessDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string? DirectionId { get; set; }
        public string? DivisionId { get; set; }
    }
}
