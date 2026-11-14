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

            // Only the direction's own fields: the controller binds the entity, and EF would insert a posted
            // "divisions" graph (and their users) along with it (security audit 2026-11-14, mass assignment)
            return await _repository.AddAsync(new Direction
            {
                Name = direction.Name,
                Abbreviation = direction.Abbreviation,
                Type = direction.Type,
            });
        }

        public async Task UpdateAsync(string id, Direction direction)
        {
            var existing = await _repository.GetByIdAsync(id) ?? throw new KeyNotFoundException($"Direction with id {id} not found");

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
