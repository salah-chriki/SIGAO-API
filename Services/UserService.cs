using sigao.api.Models;
using sigao.api.Utilities;
using sigao.api.Interfaces;
using sigao.api.Mappers;
using sigao.api.DTOs;

namespace sigao.api.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _repository;
        private readonly IPasswordService _passwordService;
        private readonly IUserProjectAccessService _userProjectAccessService;
        private readonly IUserPermissionService _userPermissionService;
        private readonly ILogger<UserService> _logger;
        public UserService(
            IUserRepository repository,
            IPasswordService passwordService,
            IUserProjectAccessService userProjectAccessService,
            IUserPermissionService userPermissionService,
            ILogger<UserService> logger)
        {
            _repository = repository;
            _passwordService = passwordService;
            _userProjectAccessService = userProjectAccessService;
            _userPermissionService = userPermissionService;
            _logger = logger;
        }

        public async Task<IEnumerable<UserDto>> GetAllAsync()
        {
            _logger.LogDebug("Retrieving all users");
            try
            {
                var users = await _repository.GetAllAsync();
                var userDtos = UserMapper.ToDtos(users);
                _logger.LogDebug("Successfully retrieved {UserCount} users", userDtos.Count());
                return userDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving users");
                throw;
            }
        }

        public async Task<UserDto?> GetByIdAsync(string id)
        {
            var user = await _repository.GetByIdAsync(id);
            return user == null ? null : UserMapper.ToDto(user);
        }

        public async Task<UserDto> CreateAsync(CreateUserRequest createUserRequest)
        {
            // Add business logic validation here
            if (string.IsNullOrWhiteSpace(createUserRequest.Email))
                throw new ArgumentException("Email is required");

            if (string.IsNullOrWhiteSpace(createUserRequest.FullName))
                throw new ArgumentException("Full name is required");

            // Stored trimmed, the e-mail in lower case: " Jean@ONSSA.gov.ma" and "jean@onssa.gov.ma" are one account
            createUserRequest.FullName = createUserRequest.FullName.Trim();
            createUserRequest.Email = createUserRequest.Email.Trim().ToLowerInvariant();

            // Check if email already exists (no need for details here, just checking existence)
            var existing = await _repository.GetByEmailAsync(createUserRequest.Email);
            if (existing != null)
                throw new InvalidOperationException("User with this email already exists");

            // the same password rules as every other way of setting one (POST /api/auth/create-user, resets)
            if (!_passwordService.ValidatePasswordComplexity(createUserRequest.Password))
                throw new ArgumentException("Password does not meet complexity requirements");

            var user = new User
            {
                FullName = createUserRequest.FullName,
                Email = createUserRequest.Email,
                PasswordHash = _passwordService.HashPassword(createUserRequest.Password),
                Role = UserRoles.Require(createUserRequest.Role),
                DirectionId = createUserRequest.DirectionId,
                DivisionId = createUserRequest.DivisionId,
                IsActive = true
            };

            var created = await _repository.AddAsync(user);

            await _userPermissionService.SyncPermissionsForRoleAsync(
                created.Id,
                user.Role,
                createUserRequest.Permissions);

            // Sync user project access if provided
            if (createUserRequest.ProjectAccesses.Any())
            {
                await _userProjectAccessService.SyncUserProjectAccessAsync(created.Id, createUserRequest.ProjectAccesses);
            }

            return UserMapper.ToDto(created);
        }

        public async Task UpdateAsync(string id, User user)
        {
            var existing = await _repository.GetByIdAsync(id) ?? throw new KeyNotFoundException($"User with id {id} not found");

            // Update properties
            existing.FullName = user.FullName;
            existing.Email = user.Email;
            existing.Role = user.Role;
            existing.IsActive = user.IsActive;
            existing.DirectionId = user.DirectionId;
            existing.DivisionId = user.DivisionId;
            existing.UpdatedAt = DateTime.UtcNow;

            await _repository.UpdateAsync(existing);
        }

        public async Task UpdateAsync(string id, UpdateUserRequest updateUserRequest, bool callerIsAdmin)
        {
            _logger.LogInformation("Updating user with ID: {UserId}", id);

            var existing = await _repository.GetByIdAsync(id) ?? throw new KeyNotFoundException($"User with id {id} not found");
            updateUserRequest.FullName = updateUserRequest.FullName.Trim();
            updateUserRequest.Email = updateUserRequest.Email.Trim().ToLowerInvariant();
            if (updateUserRequest.FullName.Length < 2)
                throw new ArgumentException("Full name must be at least 2 characters long");

            // Check if email is being changed and if it already exists (no need for details here, just checking existence)
            if (!string.Equals(existing.Email, updateUserRequest.Email, StringComparison.OrdinalIgnoreCase))
            {
                var emailExists = await _repository.GetByEmailAsync(updateUserRequest.Email);
                if (emailExists != null)
                    throw new InvalidOperationException("User with this email already exists");
            }

            // Update properties. Role, status, organisation, permissions and data scope are administrator-only:
            // a user editing their own profile can change their name and e-mail and nothing else.
            existing.FullName = updateUserRequest.FullName;
            existing.Email = updateUserRequest.Email;
            if (callerIsAdmin)
            {
                existing.Role = UserRoles.Require(updateUserRequest.Role);
                if (updateUserRequest.IsActive.HasValue) existing.IsActive = updateUserRequest.IsActive.Value;
                existing.DirectionId = updateUserRequest.DirectionId;
                existing.DivisionId = updateUserRequest.DivisionId;
            }
            existing.UpdatedAt = DateTime.UtcNow;

            await _repository.UpdateAsync(existing);

            if (callerIsAdmin && updateUserRequest.Permissions != null)
            {
                await _userPermissionService.SyncPermissionsForRoleAsync(
                    id,
                    existing.Role,
                    updateUserRequest.Permissions);
            }

            // An omitted list leaves the user's data scope as it is (it used to wipe it)
            if (callerIsAdmin && updateUserRequest.ProjectAccesses != null)
            {
                await _userProjectAccessService.SyncUserProjectAccessAsync(id, updateUserRequest.ProjectAccesses);
            }

            _logger.LogInformation("Successfully updated user {UserId}", id);
        }

        public async Task DeleteAsync(string id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"User with id {id} not found");

            await _repository.DeleteAsync(id);
        }

        public async Task<UserDto?> GetByEmailAsync(string email)
        {
            var user = await _repository.GetByEmailWithDetailsAsync(email);
            return user == null ? null : UserMapper.ToDto(user);
        }

        public async Task<IEnumerable<UserDto>> GetActiveUsersAsync()
        {
            var users = await _repository.GetActiveUsersAsync();
            return UserMapper.ToDtos(users);
        }

        public async Task<UserDto?> GetByIdWithDetailsAsync(string id)
        {
            var user = await _repository.GetByIdWithDetailsAsync(id);
            return user == null ? null : UserMapper.ToDto(user);
        }

        public async Task<IEnumerable<UserDto>> GetAllWithDetailsAsync()
        {
            var users = await _repository.GetAllWithDetailsAsync();
            return UserMapper.ToDtos(users);
        }

        // The /users page's filters, applied on the server to the list GetAll serves (same scope, same order)
        public async Task<PagedResultDto<UserListItemDto>> GetPageAsync(string? userId, UserPageQuery query)
        {
            // the same users, in the same order, as GetAllWithDetailsAsync / GetAllWithDetailsByUserAccessAsync serve
            var users = string.IsNullOrWhiteSpace(userId)
                ? await _repository.GetAllWithDetailsAsync()
                : await _repository.GetAllWithDetailsByUserAccessAsync(userId);

            var now = DateTime.UtcNow;
            var status = PageRequest.IsAny(query.Status) ? null : query.Status!.Trim();
            var words = SearchText.Words(query.Search);
            // filtered on the mapped values: the DTO's direction is the division's when the user has one
            var matching = users
                .Select(u => (User: u, Dto: UserMapper.ToDto(u, new UserListItemDto
                {
                    AccountStatus = AccountStatus.Of(u, now),
                    LastLoginAt = u.LastLoginAt,
                })))
                .Where(x => SearchText.Matches(words, x.Dto.FullName, x.Dto.Email))
                .Where(x => PageRequest.Accepts(query.Role, x.Dto.Role))
                .Where(x => PageRequest.Accepts(query.DirectionId, x.Dto.DirectionId))
                .Where(x => PageRequest.Accepts(query.DivisionId, x.Dto.DivisionId))
                .Where(x => status == null || AccountStatus.Is(x.User, status, now))
                .Select(x => x.Dto)
                .ToList();

            var (page, pageSize) = PageRequest.Normalize(query.Page, query.PageSize);
            return new PagedResultDto<UserListItemDto>
            {
                Items = matching.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
                Total = matching.Count
            };
        }

        public async Task<IEnumerable<UserDto>> GetAllWithDetailsByUserAccessAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                throw new ArgumentException("User id is required", nameof(userId));

            var users = await _repository.GetAllWithDetailsByUserAccessAsync(userId);
            return UserMapper.ToDtos(users);
        }

        public async Task FillDirectionIdInUsersAsync()
        {
            _logger.LogInformation("Filling DirectionId for users");
            await _repository.FillDirectionIdInUsersAsync();
            _logger.LogInformation("Finished filling DirectionId for users");
        }

        public async Task<IEnumerable<UserDto>> GetUsersWithAccessToProjectAsync(string projectId)
        {
            if (string.IsNullOrWhiteSpace(projectId))
                throw new ArgumentException("projectId is required", nameof(projectId));

            _logger.LogDebug("Retrieving users with access to project {ProjectId}", projectId);

            try
            {
                var users = await _repository.GetUsersWithAccessToProjectAsync(projectId);
                var userDtos = UserMapper.ToDtos(users);
                _logger.LogDebug("Successfully retrieved {UserCount} users with access to project {ProjectId}", userDtos.Count(), projectId);
                return userDtos;
            }
            catch (KeyNotFoundException)
            {
                throw;
            }
            catch (ArgumentException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving users with access to project {ProjectId}", projectId);
                throw;
            }
        }
    }
}
