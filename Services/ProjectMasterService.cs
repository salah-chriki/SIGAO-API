using sigao.api.Utilities;
using sigao.api.Interfaces;
using sigao.api.Mappers;
using sigao.api.DTOs;

namespace sigao.api.Services
{
    public class ProjectMasterService : IProjectMasterService
    {
        private readonly IProjectMasterRepository _repository;

        public ProjectMasterService(IProjectMasterRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<ProjectMasterDto>> GetAllAsync(string? userId = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                var projectMasters = await _repository.GetAllAsync();
                return ProjectMasterMapper.ToDtos(projectMasters);
            }

            var userProjectMasters = await _repository.GetByUserAccessAsync(userId);
            return ProjectMasterMapper.ToDtos(userProjectMasters);
        }

        // The /projects-cadres page's filters, applied on the server to the list GetAllAsync(userId) serves
        public async Task<PagedResultDto<ProjectMasterDto>> GetPageAsync(string? userId, ProjectMasterPageQuery query)
        {
            var projectMasters = await GetAllAsync(userId);

            var words = SearchText.Words(query.Search);
            var matching = projectMasters
                .Where(pm => SearchText.Matches(words, pm.Title, pm.Identifier, pm.Description))
                .Where(pm => PageRequest.Accepts(query.DirectionId, pm.DirectionId))
                .Where(pm => PageRequest.Accepts(query.DivisionId, pm.DivisionId))
                .Where(pm => PageRequest.Accepts(query.Priority, pm.Priority))
                .Where(pm => PageRequest.Accepts(query.Nature, pm.Nature))
                .Where(pm => PageRequest.Accepts(query.PassationMode, pm.PassationMode))
                .Where(pm => PageRequest.IsAny(query.Ppm) || pm.IsPpm == (query.Ppm!.Trim() == "yes"))
                .Where(pm => PageRequest.IsAny(query.LaunchYear) || pm.ExpectedLaunchDate.Year.ToString(System.Globalization.CultureInfo.InvariantCulture) == query.LaunchYear!.Trim())
                .ToList();

            var (page, pageSize) = PageRequest.Normalize(query.Page, query.PageSize);
            return new PagedResultDto<ProjectMasterDto>
            {
                Items = matching.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
                Total = matching.Count
            };
        }

        public async Task<ProjectMasterDto?> GetByIdAsync(string id)
        {
            var projectMaster = await _repository.GetByIdAsync(id);
            return projectMaster == null ? null : ProjectMasterMapper.ToDto(projectMaster);
        }

        public async Task<ProjectMasterDto> CreateAsync(ProjectMaster projectMaster)
        {
            // Add business logic validation here if needed
            if (string.IsNullOrWhiteSpace(projectMaster.Title))
                throw new ArgumentException("Project title is required");

            if (string.IsNullOrWhiteSpace(projectMaster.Identifier))
                throw new ArgumentException("Project identifier is required");
            projectMaster.Title = projectMaster.Title.Trim();
            projectMaster.Description = projectMaster.Description?.Trim() ?? string.Empty;

            // Check if identifier already exists
            var existing = await _repository.GetByIdentifierAsync(projectMaster.Identifier);
            if (existing != null)
                throw new InvalidOperationException("Project with this identifier already exists");

            // Only the master's own fields are kept. The controller binds the entity from the request body, and EF
            // inserts every new object it reaches: a nested "division" or "projects" graph used to create divisions,
            // users (with any role) and whole dossiers in any stage (security audit 2026-11-14, mass assignment).
            var created = await _repository.AddAsync(new ProjectMaster
            {
                Identifier = projectMaster.Identifier.Trim(),
                Title = projectMaster.Title,
                Description = projectMaster.Description,
                DivisionId = projectMaster.DivisionId,
                Priority = projectMaster.Priority,
                ExpectedLaunchDate = projectMaster.ExpectedLaunchDate,
                Nature = projectMaster.Nature,
                PassationMode = projectMaster.PassationMode,
                IsPpm = projectMaster.IsPpm,
            });
            return ProjectMasterMapper.ToDto(created);
        }

        public async Task UpdateAsync(string id, ProjectMaster projectMaster)
        {
            var existing = await _repository.GetByIdAsync(id) ?? throw new KeyNotFoundException($"ProjectMaster with id {id} not found");

            // the same rule as on creation: an update could blank the title
            if (string.IsNullOrWhiteSpace(projectMaster.Title))
                throw new ArgumentException("Project title is required");

            // Update properties
            existing.Title = projectMaster.Title.Trim();
            existing.Description = projectMaster.Description?.Trim() ?? string.Empty;
            // existing.DirectionId = projectMaster.DirectionId;
            existing.DivisionId = projectMaster.DivisionId;
            existing.Priority = projectMaster.Priority;
            existing.ExpectedLaunchDate = projectMaster.ExpectedLaunchDate;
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

        public async Task<IEnumerable<ProjectMasterDto>> GetByDirectionAsync(string directionId)
        {
            var projectMasters = await _repository.GetByDirectionAsync(directionId);
            return ProjectMasterMapper.ToDtos(projectMasters);
        }

        public async Task<IEnumerable<ProjectMasterDto>> GetByDivisionAsync(string divisionId)
        {
            var projectMasters = await _repository.GetByDivisionAsync(divisionId);
            return ProjectMasterMapper.ToDtos(projectMasters);
        }

        public async Task<IEnumerable<ProjectMasterSummaryDto>> GetProjectMasterSummaryAsync()
        {
            var projectMasters = await _repository.GetAllWithProjectsAsync();
            return ProjectMasterMapper.ToSummaryDtos(projectMasters);
        }

        public async Task<IEnumerable<ProjectMasterDto>> GetProjectMastersForUserAsync(string userId)
        {
            var projectMasters = await _repository.GetByUserAccessAsync(userId);
            return ProjectMasterMapper.ToDtos(projectMasters);
        }

        // Use GetAllAsync(userId) for per-user results
    }
}
