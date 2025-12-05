using Serilog;
using sigao.api.Core.Interfaces;
using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Core.BusinessLogic
{
    /// <summary>
    /// BidManager - temporarily disabled during Multi-Lot migration.
    /// Bids are now managed at the Lot level, not Project level.
    /// TODO: Reimplement for Lot-level bid handling.
    /// </summary>
    public class BidManager : IBidManager
    {
        public BidManager() {}

        public void UpdateLotBids(Lot lot, LotDto lotDto)
        {
            if (lotDto.Bids == null) return;

            // 1. Identify existing bids by ID
            var existingBids = lot.Bids.ToDictionary(b => b.Id);
            var incomingBids = lotDto.Bids.ToList();
            var incomingBidIds = incomingBids.Where(b => b.Id != 0).Select(b => b.Id).ToHashSet();

            // 2. Remove bids that are no longer present
            var bidsToRemove = existingBids.Keys.Where(id => !incomingBidIds.Contains(id)).ToList();
            foreach (var id in bidsToRemove)
            {
                var bidToRemove = existingBids[id];
                lot.Bids.Remove(bidToRemove);
                Log.Information("Removed bid {BidId} from Lot {LotNumber}", id, lot.LotNumber);
            }

            // 3. Add or Update bids
            foreach (var incomingBid in incomingBids)
            {
                if (incomingBid.Id == 0)
                {
                    // New Bid
                    lot.Bids.Add(incomingBid);
                    Log.Information("Added new bid to Lot {LotNumber}", lot.LotNumber);
                }
                else if (existingBids.TryGetValue(incomingBid.Id, out var existingBid))
                {
                    // Update existing Bid
                    UpdateBidProperties(existingBid, incomingBid);
                }
            }
        }

        public void UpdateBidProperties(Bid existingBid, Bid updatedBid)
        {
            Log.Information("Updating properties for bid {BidId}", existingBid.Id);

            existingBid.CompanyName = updatedBid.CompanyName;
            existingBid.TaxId = updatedBid.TaxId;
            existingBid.Amount = updatedBid.Amount;
            existingBid.ExecutionTimeframe = updatedBid.ExecutionTimeframe;
            existingBid.SubmissionDate = updatedBid.SubmissionDate;
            existingBid.Observations = updatedBid.Observations;

            Log.Information("Completed updating properties for bid {BidId}", existingBid.Id);
        }
    }
}
