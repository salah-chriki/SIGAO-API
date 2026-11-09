using sigao.api.DTOs;
using sigao.api.Models;


namespace sigao.api.Mappers
{
    public static class UserMapper
    {
        public static UserDto ToDto(User user) => ToDto(user, new UserDto());

        // Fills a UserDto or a subclass of it (UserListItemDto)
        public static T ToDto<T>(User user, T userDto) where T : UserDto
        {
            userDto.Id = user.Id;
            userDto.FullName = user.FullName;
            userDto.Email = user.Email;
            userDto.Role = user.Role;
            userDto.IsActive = user.IsActive;
            userDto.DirectionId = user.DirectionId;
            userDto.DirectionAbbreviation = user.Direction?.Abbreviation;
            userDto.DivisionId = user.DivisionId;
            userDto.DivisionAbbreviation = user.Division?.Abbreviation;
            userDto.CreatedAt = user.CreatedAt;
            userDto.UpdatedAt = user.UpdatedAt;
            userDto.Permissions = Permissions.GetEffectivePermissions(user.Role, user.Permissions).ToList();

            // Safely get DirectionId from Division if available
            if (user.Division != null)
            {
                userDto.DirectionId = user.Division.DirectionId;
            }

            // Map ProjectAccesses
            if (user.ProjectAccesses != null)
            {
                userDto.ProjectAccesses = user.ProjectAccesses.Select(pa => new UserProjectAccessDto
                {
                    Id = pa.Id,
                    UserId = pa.UserId,
                    DirectionId = pa.DirectionId,
                    DivisionId = pa.DivisionId
                }).ToList();
            }

            return userDto;
        }

        public static IEnumerable<UserDto> ToDtos(IEnumerable<User> users)
        {
            return users.Select(ToDto);
        }
        public static User ToModel(UserDto dto)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));

            var user = new User
            {
                Id = dto.Id,
                FullName = dto.FullName,
                Email = dto.Email,
                Role = dto.Role,
                IsActive = dto.IsActive,
                DirectionId = dto.DirectionId,
                DivisionId = dto.DivisionId,
                CreatedAt = dto.CreatedAt,
                UpdatedAt = dto.UpdatedAt
            };

            // Set DirectionId if available
            // if (!string.IsNullOrEmpty(dto.DirectionId))
            // {
            //     user.DirectionId = dto.DirectionId;
            // }

            return user;
        }
    }
}
