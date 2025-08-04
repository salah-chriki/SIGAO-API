using sigao.api.Interfaces;
using sigao.api.Mappers;
using sigao.api.Models;
using sigao.api.DTOs;
using Microsoft.Extensions.Logging;

namespace sigao.api.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _repository;
        private readonly IPasswordService _passwordService;
        private readonly ILogger<UserService> _logger;

        public UserService(IUserRepository repository, IPasswordService passwordService, ILogger<UserService> logger)
        {
            _repository = repository;
            _passwordService = passwordService;
            _logger = logger;
        }

        public async Task<IEnumerable<UserDto>> GetAllAsync()
        {
            _logger.LogInformation("Retrieving all users");
            try
            {
                var users = await _repository.GetAllAsync();
                var userDtos = UserMapper.ToDtos(users);
                _logger.LogInformation("Successfully retrieved {UserCount} users", userDtos.Count());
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

            // Check if email already exists
            var existing = await _repository.GetByEmailAsync(createUserRequest.Email);
            if (existing != null)
                throw new InvalidOperationException("User with this email already exists");

            var user = new User
            {
                FullName = createUserRequest.FullName,
                Email = createUserRequest.Email,
                PasswordHash = _passwordService.HashPassword(createUserRequest.Password),
                Role = createUserRequest.Role,
                DivisionId = createUserRequest.DivisionId,
                IsActive = true
            };

            var created = await _repository.AddAsync(user);
            return UserMapper.ToDto(created);
        }

        public async Task UpdateAsync(string id, User user)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"User with id {id} not found");

            // Update properties
            existing.FullName = user.FullName;
            existing.Email = user.Email;
            existing.Role = user.Role;
            existing.IsActive = user.IsActive;
            // existing.DirectionId = user.DirectionId;
            existing.DivisionId = user.DivisionId;

            await _repository.UpdateAsync(existing);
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
            var user = await _repository.GetByEmailAsync(email);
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
    }
}