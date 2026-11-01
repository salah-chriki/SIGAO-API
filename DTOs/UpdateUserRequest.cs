using System.ComponentModel.DataAnnotations;

namespace sigao.api.DTOs
{
    public class UpdateUserRequest
    {
        [Required(ErrorMessage = "Full name is required")]
        [MinLength(2, ErrorMessage = "Full name must be at least 2 characters long")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Role is required")]
        public string Role { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
        public string? DirectionId { get; set; }
        public string? DivisionId { get; set; }
        public IEnumerable<string> Permissions { get; set; } = new List<string>();
        public IEnumerable<UserProjectAccessDto> ProjectAccesses { get; set; } = new List<UserProjectAccessDto>();
    }
}
