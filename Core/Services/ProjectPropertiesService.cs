using sigao.api.DTOs;
using sigao.api.Models;
using Serilog;
using sigao.api.Core.Interfaces;

namespace sigao.api.Core.Services
{
   
    public class ProjectPropertiesService : IProjectPropertiesService
    {
        private readonly ILogger<ProjectPropertiesService> _logger;
        private readonly IBidManager _bidManager;

        public ProjectPropertiesService(ILogger<ProjectPropertiesService> logger, IBidManager bidManager)
        {
            _logger = logger;
            _bidManager = bidManager;
        }

        public void UpdateProjectProperties(Project project, ProjectDto projectDto)
        {
            _logger.LogInformation("Updating properties for project {ProjectId}", project.Id);

            // Name is now computed from Dao.Title, so we just update Dao.Title
            project.ProjectMasterId = projectDto.ProjectMasterId;
            project.InitiatorId = projectDto.InitiatorId;

            // Update DAO properties individually to preserve entity relationships
            project.Dao.Title = projectDto.Dao.Title;
            project.Dao.Description = projectDto.Dao.Description;
            project.Dao.Stage = projectDto.Dao.Stage;
            // EstimatedBudget removed - now computed from Lots
            project.Dao.ExpectedLaunchDate = projectDto.Dao.ExpectedLaunchDate;
            project.Dao.Reference = projectDto.Dao.Reference;
            project.Dao.IsPublished = projectDto.Dao.IsPublished;
            project.Dao.CommissionTransmission = projectDto.Dao.CommissionTransmission;
            project.Dao.DaoSigned = projectDto.Dao.DaoSigned;
            
            // Update revisions by replacing the collection
            project.Dao.Revisions = projectDto.Dao.Revisions;

            // Update Lots and their Bids
            UpdateLots(project, projectDto);

            _logger.LogInformation("Successfully updated properties for project {ProjectId}", project.Id);
        }

        private void UpdateLots(Project project, ProjectDto projectDto)
        {
            if (projectDto.Dao.Lots == null) return;

            var existingLots = project.Dao.Lots.ToDictionary(l => l.Id);
            var incomingLots = projectDto.Dao.Lots.ToList();
            var incomingLotIds = incomingLots.Where(l => l.Id != 0).Select(l => l.Id).ToHashSet();

            // 1. Remove Lots
            var lotsToRemove = existingLots.Keys.Where(id => !incomingLotIds.Contains(id)).ToList();
            foreach (var id in lotsToRemove)
            {
                var lotToRemove = existingLots[id];
                project.Dao.Lots.Remove(lotToRemove);
                _logger.LogInformation("Removed Lot {LotNumber} from Project {ProjectId}", lotToRemove.LotNumber, project.Id);
            }

            // 2. Add or Update Lots
            foreach (var incomingLotDto in incomingLots)
            {
                Lot lotToUpdate;
                if (incomingLotDto.Id == 0)
                {
                    // New Lot
                    lotToUpdate = new Lot
                    {
                        ProjectId = project.Id, // Ensure FK is set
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
                    continue; // Should not happen if ID logic is correct
                }

                // Sync Bids for this Lot
                _bidManager.UpdateLotBids(lotToUpdate, incomingLotDto);
            }
        }
    }
}