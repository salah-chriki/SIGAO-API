using Microsoft.Extensions.Logging;
using sigao.api.Core.Interfaces;
using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Services
{
    public class BidService : IBidService
    {
        private readonly IBidManager _bidManager;
        private readonly ILogger<BidService> _logger;

        public BidService(
            IBidManager bidManager,
            ILogger<BidService> logger)
        {
            _bidManager = bidManager;
            _logger = logger;
        }

        public void UpdateBids(Project project, ProjectDto projectDto)
        {
            try
            {
                _logger.LogInformation("Updating bids for project {ProjectId}", project.Id);
                _bidManager.UpdateProjectBids(project, projectDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating bids for project {ProjectId}", project.Id);
                throw;
            }
        }
    }
}
