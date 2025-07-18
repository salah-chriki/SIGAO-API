using sigao.api.Interfaces;

namespace sigao.api.Services
{
    public class ProjectMasterService : IProjectMasterService
    {
        private readonly IProjectMasterRepository _repository;

        public ProjectMasterService(IProjectMasterRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<ProjectMaster>> GetAllAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<ProjectMaster?> GetByIdAsync(string id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<ProjectMaster> CreateAsync(ProjectMaster projectMaster)
        {
            // Add business logic validation here if needed
            if (string.IsNullOrWhiteSpace(projectMaster.Title))
                throw new ArgumentException("Project title is required");

            if (string.IsNullOrWhiteSpace(projectMaster.Identifier))
                throw new ArgumentException("Project identifier is required");

            // Check if identifier already exists
            var existing = await _repository.GetByIdentifierAsync(projectMaster.Identifier);
            if (existing != null)
                throw new InvalidOperationException("Project with this identifier already exists");

            return await _repository.AddAsync(projectMaster);
        }

        public async Task UpdateAsync(string id, ProjectMaster projectMaster)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"ProjectMaster with id {id} not found");

            // Update properties
            existing.Title = projectMaster.Title;
            existing.Description = projectMaster.Description;
            // existing.DirectionId = projectMaster.DirectionId;
            existing.DivisionId = projectMaster.DivisionId;
            existing.Priority = projectMaster.Priority;
            existing.StartDate = projectMaster.StartDate;
            existing.Nature = projectMaster.Nature;
            existing.PassationMode = projectMaster.PassationMode;
            existing.IsPpm = projectMaster.IsPpm;

            await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(string id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"ProjectMaster with id {id} not found");

            await _repository.DeleteAsync(id);
        }

        public async Task<IEnumerable<ProjectMaster>> GetByDirectionAsync(string directionId)
        {
            return await _repository.GetByDirectionAsync(directionId);
        }

        public async Task<IEnumerable<ProjectMaster>> GetByDivisionAsync(string divisionId)
        {
            return await _repository.GetByDivisionAsync(divisionId);
        }
    }
}