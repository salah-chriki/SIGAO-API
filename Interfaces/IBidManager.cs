using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Interfaces
{
    public interface IBidManager
    {
        void UpdateLotBids(Lot lot, LotDto lotDto);
        void UpdateBidProperties(Bid existingBid, BidDto updatedBid);
    }
}
