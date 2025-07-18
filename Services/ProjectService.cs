using sigao.api.Interfaces;

namespace sigao.api.Services
{
    public class ProjectService : IProjectService
    {
        private readonly IProjectRepository _repository;

        public ProjectService(IProjectRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Project>> GetAllAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<Project?> GetByIdAsync(string id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<Project> CreateAsync(Project project)
        {
            // Business logic validation
            if (string.IsNullOrWhiteSpace(project.Name))
                throw new ArgumentException("Project name is required");

            if (string.IsNullOrWhiteSpace(project.ProjectMasterId))
                throw new ArgumentException("Project Master ID is required");

            if (string.IsNullOrWhiteSpace(project.InitiatorId))
                throw new ArgumentException("Initiator ID is required");

            // if (string.IsNullOrWhiteSpace(project.DivisionId))
            //     throw new ArgumentException("Division ID is required");

            // if (string.IsNullOrWhiteSpace(project.DirectionId))
            //     throw new ArgumentException("Direction ID is required");

            return await _repository.AddAsync(project);
        }

        public async Task UpdateAsync(string id, Project project)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Project with id {id} not found");

            // Update properties
            existing.Name = project.Name;
            existing.ProjectMasterId = project.ProjectMasterId;
            existing.InitiatorId = project.InitiatorId;
            existing.Stage = project.Stage;
            // existing.DivisionId = project.DivisionId;
            // existing.DirectionId = project.DirectionId;
            existing.AwardedBidId = project.AwardedBidId;

            await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(string id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"Project with id {id} not found");

            await _repository.DeleteAsync(id);
        }

        public async Task<IEnumerable<Project>> GetByProjectMasterAsync(string projectMasterId)
        {
            return await _repository.GetByProjectMasterAsync(projectMasterId);
        }

        public async Task<IEnumerable<Project>> GetByInitiatorAsync(string initiatorId)
        {
            return await _repository.GetByInitiatorAsync(initiatorId);
        }

        public async Task<IEnumerable<Project>> GetByStageAsync(string stage)
        {
            return await _repository.GetByStageAsync(stage);
        }

        public async Task<Project?> GetWithDetailsAsync(string id)
        {
            return await _repository.GetWithDetailsAsync(id);
        }
    }
}