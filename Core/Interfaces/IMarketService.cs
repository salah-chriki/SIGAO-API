using sigao.api.Models;

namespace sigao.api.Core.Interfaces
{
    /// <summary>
    /// Service for managing Markets - created from awarded Lots with conditional grouping.
    /// If all lots awarded to same bidder (TaxId), they consolidate into one Market.
    /// Otherwise, each group by bidder becomes a separate Market.
    /// </summary>
    public interface IMarketService
    {
        /// <summary>
        /// Creates Markets for a project based on awarded lots.
        /// Groups lots by awarded bidder's TaxId.
        /// </summary>
        Task<IEnumerable<Market>> CreateMarketsForProjectAsync(string projectId);
        
        /// <summary>
        /// Gets all markets for a project.
        /// </summary>
        Task<IEnumerable<Market>> GetMarketsForProjectAsync(string projectId);
        
        /// <summary>
        /// Gets a market by ID.
        /// </summary>
        Task<Market?> GetByIdAsync(string marketId);
    }
}
