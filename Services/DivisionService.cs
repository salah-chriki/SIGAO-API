using sigao.api.Interfaces;

namespace sigao.api.Services
{
    public class DivisionService : IDivisionService
    {
        private readonly IDivisionRepository _repository;

        public DivisionService(IDivisionRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Division>> GetAllAsync(string? userId = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return await _repository.GetAllAsync();

            return await _repository.GetByUserAccessAsync(userId);
        }

        public async Task<Division?> GetByIdAsync(string id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<Division> CreateAsync(Division division)
        {
            // Business logic validation
            if (string.IsNullOrWhiteSpace(division.Name))
                throw new ArgumentException("Division name is required");

            if (string.IsNullOrWhiteSpace(division.Abbreviation))
                throw new ArgumentException("Division abbreviation is required");

            if (string.IsNullOrWhiteSpace(division.DirectionId))
                throw new ArgumentException("Direction ID is required");

            // Check if abbreviation already exists
            var existing = await _repository.GetByAbbreviationAsync(division.Abbreviation);
            if (existing != null)
                throw new InvalidOperationException("Division with this abbreviation already exists");

            // Only the division's own fields: the controller binds the entity, and EF would insert a posted
            // "users" or "direction" graph along with it (security audit 2026-11-14, mass assignment)
            return await _repository.AddAsync(new Division
            {
                Name = division.Name,
                Abbreviation = division.Abbreviation,
                DirectionId = division.DirectionId,
                Type = division.Type,
            });
        }

        public async Task UpdateAsync(string id, Division division)
        {
            var existing = await _repository.GetByIdAsync(id) ?? throw new KeyNotFoundException($"Division with id {id} not found");

            // Update properties
            existing.Name = division.Name;
            existing.Abbreviation = division.Abbreviation;
            existing.DirectionId = division.DirectionId;

            await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(string id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"Division with id {id} not found");

            await _repository.DeleteAsync(id);
        }

        public async Task<IEnumerable<Division>> GetByDirectionAsync(string directionId)
        {
            return await _repository.GetByDirectionAsync(directionId);
        }

        public async Task<Division?> GetByAbbreviationAsync(string abbreviation)
        {
            return await _repository.GetByAbbreviationAsync(abbreviation);
        }

        public async Task<Division?> GetWithUsersAsync(string id)
        {
            return await _repository.GetWithUsersAsync(id);
        }

        // Use GetAllAsync(userId) for per-user results
    }
}
