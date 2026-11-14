using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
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

            // Get the Dao for this project first
            var dao = await _context.Daos
                .Include(d => d.Lots)
                    .ThenInclude(l => l.Bids)
                .FirstOrDefaultAsync(d => d.ProjectId == projectId);

            if (dao == null)
            {
                _logger.LogWarning("No Dao found for project {ProjectId}", projectId);
                return [];
            }

            // Awarded lots that have no market yet. Without the second condition a repeated request (double click,
            // retry after a timeout) created a second market for the same lots and re-linked them to it, leaving the
            // first market, and whatever its contract already recorded, orphaned.
            var awardedLots = dao.Lots
                .Where(l => !string.IsNullOrEmpty(l.AwardedBidId) && string.IsNullOrEmpty(l.MarketId))
                .ToList();

            if (awardedLots.Count == 0)
            {
                _logger.LogInformation("No awarded lots found for project {ProjectId}", projectId);
                return [];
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
                var marketReference = GenerateMarketReference(projectId, lotsInGroup);

                // Create Market
                var market = new Market
                {
                    Id = Guid.NewGuid().ToString(),
                    Reference = marketReference,
                    Stage = "CONTRACTING",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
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
            // Get markets via Dao -> Lots
            var markets = await _context.Markets
                .Include(m => m.Lots)
                .Include(m => m.Contract)
                .Where(m => m.Lots.Any(l => l.Dao != null && l.Dao.ProjectId == projectId))
                .ToListAsync();

            return markets;
        }

        /// <inheritdoc />
        public async Task<Market?> GetByIdAsync(string marketId)
        {
            return await _context.Markets
                .Include(m => m.Lots)
                .Include(m => m.Contract)
                .FirstOrDefaultAsync(m => m.Id == marketId);
        }

        private static string GenerateMarketReference(string projectId, List<Lot> lots)
        {
            var year = DateTime.UtcNow.Year;
            var projectShort = projectId.Length > 8 ? projectId[..8] : projectId;
            var lotNumbers = string.Join("-", lots.Select(l => l.LotNumber));

            return $"MARKET-{projectShort}-{year}-{lotNumbers}";
        }
    }
}
