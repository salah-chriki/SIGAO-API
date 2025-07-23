using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Mappers;

namespace sigao.api.Services
{
    public class ProjectService : IProjectService
    {
        private readonly IProjectRepository _repository;
        private readonly IProjectHistoryRepository _historyRepository;

        public ProjectService(IProjectRepository repository, IProjectHistoryRepository historyRepository)
        {
            _repository = repository;
            _historyRepository = historyRepository;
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

        public async Task UpdateAsync(string id, ProjectDto projectDto)
        {
            var existing = await _repository.GetWithDetailsAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Project with id {id} not found");

            // Update properties
            existing.Name = projectDto.Name;
            existing.ProjectMasterId = projectDto.ProjectMasterId;
            existing.InitiatorId = projectDto.InitiatorId;
            existing.Stage = projectDto.Stage;
            existing.Dao = projectDto.Dao;
            existing.Contract = projectDto.Contract;
            existing.AwardedBidId = projectDto.AwardedBidId;

            // Handle Bids collection
            if (existing.Bids == null)
            {
                existing.Bids = new List<Bid>();
            }

            var existingBidIds = existing.Bids.Select(b => b.Id).ToHashSet();
            var incomingBidIds = projectDto.Bids?.Select(b => b.Id).ToHashSet() ?? new HashSet<int>();

            // Add new bids and update existing ones
            if (projectDto.Bids != null)
            {
                foreach (var bidDto in projectDto.Bids)
                {
                    if (bidDto.Id == 0 || !existingBidIds.Contains(bidDto.Id)) // New bid
                    {
                        existing.Bids.Add(bidDto);
                    }
                    else // Existing bid, update properties
                    {
                        var existingBid = existing.Bids.FirstOrDefault(b => b.Id == bidDto.Id);
                        if (existingBid != null)
                        {
                            existingBid.CompanyName = bidDto.CompanyName;
                            existingBid.TaxId = bidDto.TaxId;
                            existingBid.Amount = bidDto.Amount;
                            existingBid.ExecutionTimeframe = bidDto.ExecutionTimeframe;
                            existingBid.SubmissionDate = bidDto.SubmissionDate;
                            existingBid.Observations = bidDto.Observations;
                        }
                    }
                }
            }

            // Remove bids that are no longer in the incoming DTO
            var bidsToRemove = existing.Bids
                                    .Where(b => !incomingBidIds.Contains(b.Id))
                                    .ToList();
            foreach (var bid in bidsToRemove)
            {
                existing.Bids.Remove(bid);
            }

            // Handle Project History (existing logic)
            try
            {
                if (projectDto.History == null || !projectDto.History.Any())
                {
                    Console.WriteLine("No history entries to save.");
                }
                else
                {
                    foreach (var historyDto in projectDto.History)
                    {
                        try
                        {
                            var model = ProjectHistoryMapper.ToModel(historyDto);
                            model.ProjectId = projectDto.Id;
                            await _historyRepository.AddAsync(model);
                        }
                        catch (Exception innerEx)
                        {
                            // Handle error for individual history item
                            Console.WriteLine($"Failed to save history ID {historyDto.Id}: {innerEx.Message}");
                            // Optionally continue or collect errors for reporting
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Handle general error (e.g., repository failure)
                Console.WriteLine($"Unexpected error while saving history list: {ex.Message}");
            }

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
