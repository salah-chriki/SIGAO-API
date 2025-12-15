using sigao.api.DTOs;
using sigao.api.Models;
using Serilog;
using sigao.api.Interfaces;
using sigao.api.Data;

namespace sigao.api.Services
{
   
    public class ProjectPropertiesService : IProjectPropertiesService
    {
        private readonly ILogger<ProjectPropertiesService> _logger;
        private readonly IBidManager _bidManager;
        private readonly AppDbContext _context;

        public ProjectPropertiesService(ILogger<ProjectPropertiesService> logger, IBidManager bidManager, AppDbContext context)
        {
            _logger = logger;
            _bidManager = bidManager;
            _context = context;
        }

        public void UpdateProjectProperties(Project project, ProjectDto projectDto)
        {
            _logger.LogInformation("Updating properties for project {ProjectId}", project.Id);

            project.ProjectMasterId = projectDto.ProjectMasterId;
            project.InitiatorId = projectDto.InitiatorId;

            // Update DAO properties
            if (project.Dao != null)
            {
                project.Dao.Title = projectDto.Dao.Title;
                project.Dao.Description = projectDto.Dao.Description;
                project.Dao.Stage = projectDto.Dao.Stage;
                project.Dao.ExpectedLaunchDate = projectDto.Dao.ExpectedLaunchDate;
                project.Dao.Reference = projectDto.Dao.Reference;
                project.Dao.IsPublished = projectDto.Dao.IsPublished;
                project.Dao.CommissionTransmission = projectDto.Dao.CommissionTransmission;
                project.Dao.DaoSigned = projectDto.Dao.DaoSigned;
                // Revisions are now polymorphic - managed separately

                // Update Lots and their Bids
                UpdateLots(project, projectDto);
            }

            _logger.LogInformation("Successfully updated properties for project {ProjectId}", project.Id);
        }

        private void UpdateLots(Project project, ProjectDto projectDto)
        {
            if (projectDto.Dao.Lots == null || project.Dao == null) return;

            var existingLots = project.Dao.Lots.ToDictionary(l => l.Id);
            var incomingLots = projectDto.Dao.Lots.ToList();
            var incomingLotIds = incomingLots
                .Where(l => !string.IsNullOrEmpty(l.Id))
                .Select(l => l.Id)
                .ToHashSet();

            // 1. Remove Lots - use DbContext to actually delete, not just orphan
            var lotsToRemove = existingLots.Keys.Where(id => !incomingLotIds.Contains(id)).ToList();
            foreach (var id in lotsToRemove)
            {
                var lotToRemove = existingLots[id];
                _context.Set<Lot>().Remove(lotToRemove);  // Actually delete from DB
                project.Dao.Lots.Remove(lotToRemove);
                _logger.LogInformation("Removed Lot {LotNumber} from Project {ProjectId}", lotToRemove.LotNumber, project.Id);
            }

            // 2. Add or Update Lots
            foreach (var incomingLotDto in incomingLots)
            {
                Lot? lotToUpdate;
                if (string.IsNullOrEmpty(incomingLotDto.Id))
                {
                    // New Lot
                    lotToUpdate = new Lot
                    {
                        DaoId = project.Dao.Id,
                        LotNumber = incomingLotDto.LotNumber,
                        Title = incomingLotDto.Title,
                        Description = incomingLotDto.Description,
                        EstimatedBudget = incomingLotDto.EstimatedBudget,
                        MarketId = incomingLotDto.MarketId,
                        AwardedBidId = incomingLotDto.AwardedBidId
                    };
                    project.Dao.Lots.Add(lotToUpdate);
                    _logger.LogInformation("Added new Lot {LotNumber} to Project {ProjectId}", incomingLotDto.LotNumber, project.Id);
                }
                else if (existingLots.TryGetValue(incomingLotDto.Id, out lotToUpdate))
                {
                    // Update existing Lot
                    lotToUpdate.LotNumber = incomingLotDto.LotNumber;
                    lotToUpdate.Title = incomingLotDto.Title;
                    lotToUpdate.Description = incomingLotDto.Description;
                    lotToUpdate.EstimatedBudget = incomingLotDto.EstimatedBudget;
                    lotToUpdate.MarketId = incomingLotDto.MarketId;
                    lotToUpdate.AwardedBidId = incomingLotDto.AwardedBidId;
                }
                else
                {
                    continue;
                }

                // Sync Bids for this Lot
                _bidManager.UpdateLotBids(lotToUpdate, incomingLotDto);
            }
        }
    }
}