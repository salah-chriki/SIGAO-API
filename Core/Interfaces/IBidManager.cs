using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Core.Interfaces
{
    public interface IBidManager
    {
        void UpdateProjectBids(Project project, ProjectDto projectDto);
        void UpdateBidProperties(Bid existingBid, Bid updatedBid);
    }
}
