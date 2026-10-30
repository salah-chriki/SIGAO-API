using Serilog;
using sigao.api.Interfaces;
using sigao.api.DTOs;
using sigao.api.Models;
using sigao.api.Data;

namespace sigao.api.Services
{
    /// <summary>
    /// BidManager - handles Lot-level bid management with string IDs.
    /// </summary>
    public class BidManager : IBidManager
    {
        private readonly AppDbContext _context;
        
        public BidManager(AppDbContext context) 
        {
            _context = context;
        }

        public void UpdateLotBids(Lot lot, LotDto lotDto)
        {
            if (lotDto.Bids == null) return;            

            // 1. Identify existing bids by ID (string)
            var existingBids = lot.Bids.ToDictionary(b => b.Id);
            var incomingBids = lotDto.Bids.ToList();
            var incomingBidIds = incomingBids
                .Where(b => !string.IsNullOrEmpty(b.Id))
                .Select(b => b.Id)
                .ToHashSet();

            // 2. Remove bids that are no longer present - use DbContext to actually delete
            var bidsToRemove = existingBids.Keys.Where(id => !incomingBidIds.Contains(id)).ToList();
            foreach (var id in bidsToRemove)
            {
                var bidToRemove = existingBids[id];
                _context.Set<Bid>().Remove(bidToRemove);  // Actually delete from DB
                lot.Bids.Remove(bidToRemove);
                Log.Information("Removed bid {BidId} from Lot {LotNumber}", id, lot.LotNumber);
            }

            // 3. Add or Update bids
            foreach (var incomingBidDto in incomingBids)
            {
                if (string.IsNullOrEmpty(incomingBidDto.Id))
                {
                    // New Bid
                    var newBid = new Bid
                    {
                        LotId = lot.Id,
                        CompanyName = incomingBidDto.CompanyName,
                        TaxId = incomingBidDto.TaxId,
                        Amount = incomingBidDto.Amount,
                        ExecutionTimeframe = incomingBidDto.ExecutionTimeframe,
                        SubmissionDate = incomingBidDto.SubmissionDate,
                        Observations = incomingBidDto.Observations
                    };
                    lot.Bids.Add(newBid);
                    lot.AwardedBidId = newBid.Id;
                    Log.Information("Added new bid to Lot {LotNumber}", lot.LotNumber);
                }
                else if (existingBids.TryGetValue(incomingBidDto.Id, out var existingBid))
                {
                    // Update existing Bid
                    UpdateBidProperties(existingBid, incomingBidDto);
                }
            }
        }

        public void UpdateBidProperties(Bid existingBid, BidDto updatedBid)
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
