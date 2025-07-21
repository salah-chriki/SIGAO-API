using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Mappers;

namespace sigao.api.Services
{
    public class ProjectService : IProjectService
    {
        private readonly IProjectRepository _repository;

        public ProjectService(IProjectRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<ProjectDto>> GetAllAsync()
        {
            var projects = await _repository.GetAllAsync();
            return ProjectMapper.ToDtos(projects);
        }

        public async Task<ProjectDto?> GetByIdAsync(string id)
        {
            var project = await _repository.GetByIdAsync(id);
            return project == null ? null : ProjectMapper.ToDto(project);
        }

        public async Task<ProjectDto> CreateAsync(Project project)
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

            var created = await _repository.AddAsync(project);
            return ProjectMapper.ToDto(created);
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

        public async Task<IEnumerable<ProjectDto>> GetByProjectMasterAsync(string projectMasterId)
        {
            var projects = await _repository.GetByProjectMasterAsync(projectMasterId);
            return ProjectMapper.ToDtos(projects);
        }

        public async Task<IEnumerable<ProjectDto>> GetByInitiatorAsync(string initiatorId)
        {
            var projects = await _repository.GetByInitiatorAsync(initiatorId);
            return ProjectMapper.ToDtos(projects);
        }

        public async Task<IEnumerable<ProjectDto>> GetByStageAsync(string stage)
        {
            var projects = await _repository.GetByStageAsync(stage);
            return ProjectMapper.ToDtos(projects);
        }

        public async Task<ProjectDto?> GetWithDetailsAsync(string id)
        {
            var project = await _repository.GetWithDetailsAsync(id);
            return project == null ? null : ProjectMapper.ToDto(project);
        }
    }
}