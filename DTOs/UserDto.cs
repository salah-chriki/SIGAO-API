namespace sigao.api.DTOs
{
    public class UserDto
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string? DirectionId { get; set; }
        public string? DirectionAbbreviation { get; set; }
        public string? DivisionId { get; set; }
        public string? DivisionAbbreviation { get; set; }
        public List<UserProjectAccessDto> ProjectAccesses { get; set; } = new List<UserProjectAccessDto>();
        public List<string> Permissions { get; set; } = new List<string>();

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
