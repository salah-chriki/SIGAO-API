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
                
                // Bids are now at Lot level - iterate and sync each lot's bids
                foreach (var lotDto in projectDto.Dao.Lots)
                {
                    // Find corresponding entity Lot
                    var lot = project.Dao.Lots.FirstOrDefault(l => l.Id == lotDto.Id);
                    if (lot != null)
                    {
                        _bidManager.UpdateLotBids(lot, lotDto);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error updating bids for project {ProjectId}", project.Id);
                throw;
            }
        }
    }
}
