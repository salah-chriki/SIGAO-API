using Serilog;
using sigao.api.Core.Interfaces;
using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Services
{
    public class BidService : IBidService
    {
        private readonly IBidManager _bidManager;
        public BidService(
            IBidManager bidManager,
            ILogger<BidService> logger)
        {
            _bidManager = bidManager;
        }

        public void UpdateBids(Project project, ProjectDto projectDto)
        {
            try
            {
                Log.Information("Updating bids for project {ProjectId}", project.Id);
                _bidManager.UpdateProjectBids(project, projectDto);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error updating bids for project {ProjectId}", project.Id);
                throw;
            }
        }
    }
}
