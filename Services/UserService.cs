using sigao.api.Interfaces;

namespace sigao.api.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _repository;

        public UserService(IUserRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<User>> GetAllAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<User?> GetByIdAsync(string id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<User> CreateAsync(User user)
        {
            // Add business logic validation here
            if (string.IsNullOrWhiteSpace(user.Email))
                throw new ArgumentException("Email is required");

            if (string.IsNullOrWhiteSpace(user.FullName))
                throw new ArgumentException("Full name is required");

            // Check if email already exists
            var existing = await _repository.GetByEmailAsync(user.Email);
            if (existing != null)
                throw new InvalidOperationException("User with this email already exists");

            return await _repository.AddAsync(user);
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

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _repository.GetByEmailAsync(email);
        }

        public async Task<IEnumerable<User>> GetActiveUsersAsync()
        {
            return await _repository.GetActiveUsersAsync();
        }

        public async Task<User?> GetByIdWithDetailsAsync(string id)
        {
            return await _repository.GetByIdWithDetailsAsync(id);
        }

        public async Task<IEnumerable<User>> GetAllWithDetailsAsync()
        {
            return await _repository.GetAllWithDetailsAsync();
        }
    }
}