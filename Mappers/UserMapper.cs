using sigao.api.DTOs;


namespace sigao.api.Mappers
{
    public static class UserMapper
    {
        public static UserDto ToDto(User user)
        {
            var userDto = new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive,
                DivisionId = user.DivisionId,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt
            };
            
            // Safely get DirectionId from Division if available
            if (user.Division != null)
            {
                userDto.DirectionId = user.Division.DirectionId;
            }

            return userDto;
        }

        public static IEnumerable<UserDto> ToDtos(IEnumerable<User> users)
        {
            return users.Select(ToDto);
        }
    }
}