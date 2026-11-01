using sigao.api.Interfaces;

namespace sigao.api.Services
{
    public class DirectionService : IDirectionService
    {
        private readonly IDirectionRepository _repository;

        public DirectionService(IDirectionRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Direction>> GetAllAsync(string? userId = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return await _repository.GetAllAsync();

            return await _repository.GetByUserAccessAsync(userId);
        }

        public async Task<Direction?> GetByIdAsync(string id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<Direction> CreateAsync(Direction direction)
        {
            // Business logic validation
            if (string.IsNullOrWhiteSpace(direction.Name))
                throw new ArgumentException("Direction name is required");

            if (string.IsNullOrWhiteSpace(direction.Abbreviation))
                throw new ArgumentException("Direction abbreviation is required");

            // Check if abbreviation already exists
            var existing = await _repository.GetByAbbreviationAsync(direction.Abbreviation);
            if (existing != null)
                throw new InvalidOperationException("Direction with this abbreviation already exists");

            return await _repository.AddAsync(direction);
        }

        public async Task UpdateAsync(string id, Direction direction)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Direction with id {id} not found");

            // Update properties
            existing.Name = direction.Name;
            existing.Abbreviation = direction.Abbreviation;

            await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(string id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"Direction with id {id} not found");

            await _repository.DeleteAsync(id);
        }

        public async Task<Direction?> GetByAbbreviationAsync(string abbreviation)
        {
            return await _repository.GetByAbbreviationAsync(abbreviation);
        }

        public async Task<Direction?> GetWithDivisionsAsync(string id)
        {
            return await _repository.GetWithDivisionsAsync(id);
        }

        public async Task<Direction?> GetWithUsersAsync(string id)
        {
            return await _repository.GetWithUsersAsync(id);
        }

        // Use GetAllAsync(userId) for per-user results
    }
}
