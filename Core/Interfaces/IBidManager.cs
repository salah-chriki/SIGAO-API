using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Core.Interfaces
{
    public interface IBidManager
    {
        void UpdateLotBids(Lot lot, LotDto lotDto);
        void UpdateBidProperties(Bid existingBid, Bid updatedBid);
    }
}
