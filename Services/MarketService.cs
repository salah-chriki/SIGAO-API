using Microsoft.EntityFrameworkCore;
using sigao.api.Core.Interfaces;
using sigao.api.Data;
using sigao.api.Models;

namespace sigao.api.Services
{
    /// <summary>
    /// MarketService - handles creation and management of Markets from awarded Lots.
    /// Implements conditional grouping: if all lots awarded to same bidder, consolidate into one Market.
    /// </summary>
    public class MarketService : IMarketService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<MarketService> _logger;

        public MarketService(AppDbContext context, ILogger<MarketService> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<IEnumerable<Market>> CreateMarketsForProjectAsync(string projectId)
        {
            _logger.LogInformation("Creating markets for project {ProjectId}", projectId);

            // Get all awarded lots for this project (lots with AwardedBidId set)
            var awardedLots = await _context.Set<Lot>()
                .Include(l => l.Bids)
                .Where(l => l.ProjectId == projectId && l.AwardedBidId.HasValue)
                .ToListAsync();

            if (!awardedLots.Any())
            {
                _logger.LogInformation("No awarded lots found for project {ProjectId}", projectId);
                return Enumerable.Empty<Market>();
            }

            // Get the awarded bid for each lot to determine grouping by TaxId
            var lotsWithAwardedBid = awardedLots
                .Select(lot => new
                {
                    Lot = lot,
                    AwardedBid = lot.Bids.FirstOrDefault(b => b.Id == lot.AwardedBidId)
                })
                .Where(x => x.AwardedBid != null)
                .ToList();

            // Group lots by TaxId of the awarded bidder
            var groupedByBidder = lotsWithAwardedBid
                .GroupBy(x => x.AwardedBid!.TaxId)
                .ToList();

            var createdMarkets = new List<Market>();

            foreach (var group in groupedByBidder)
            {
                var taxId = group.Key;
                var lotsInGroup = group.Select(x => x.Lot).ToList();
                var firstAwardedBid = group.First().AwardedBid!;

                // Generate Market reference
                var marketReference = GenerateMarketReference(projectId, taxId, lotsInGroup);

                // Create Market
                var market = new Market
                {
                    Id = Guid.NewGuid().ToString(),
                    Reference = marketReference,
                    Stage = "CONTRACTING", // Initial stage for a new market
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    // Note: Awardee info (CompanyName, TaxId, Amount) can be derived from linked Lots' awarded bids
                    // Contract has workflow status flags, not awardee data
                    Contract = new Contract()
                };

                _context.Set<Market>().Add(market);

                // Link lots to this market
                foreach (var lot in lotsInGroup)
                {
                    lot.MarketId = market.Id;
                    _logger.LogInformation("Linked Lot {LotNumber} to Market {MarketId}", lot.LotNumber, market.Id);
                }

                createdMarkets.Add(market);
                _logger.LogInformation("Created Market {MarketId} with {LotCount} lots for TaxId {TaxId}", 
                    market.Id, lotsInGroup.Count, taxId);
            }

            await _context.SaveChangesAsync();
            
            _logger.LogInformation("Created {MarketCount} markets for project {ProjectId}", 
                createdMarkets.Count, projectId);
            
            return createdMarkets;
        }

        /// <inheritdoc />
        public async Task<IEnumerable<Market>> GetMarketsForProjectAsync(string projectId)
        {
            // Get markets via their linked lots
            var markets = await _context.Set<Market>()
                .Include(m => m.Lots)
                .Include(m => m.Contract)
                .Where(m => m.Lots.Any(l => l.ProjectId == projectId))
                .ToListAsync();

            return markets;
        }

        /// <inheritdoc />
        public async Task<Market?> GetByIdAsync(string marketId)
        {
            return await _context.Set<Market>()
                .Include(m => m.Lots)
                .Include(m => m.Contract)
                .FirstOrDefaultAsync(m => m.Id == marketId);
        }

        private string GenerateMarketReference(string projectId, string taxId, List<Lot> lots)
        {
            // Format: MARKET-{ProjectId-short}-{YYYY}-{seq}
            var year = DateTime.UtcNow.Year;
            var projectShort = projectId.Length > 8 ? projectId.Substring(0, 8) : projectId;
            var lotNumbers = string.Join("-", lots.Select(l => l.LotNumber));
            
            return $"MARKET-{projectShort}-{year}-{lotNumbers}";
        }
    }
}
