using sigao.api.Models;

namespace sigao.api.DTOs
{
    public class LotDto
    {
        public int Id { get; set; }
        public string LotNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal EstimatedBudget { get; set; }
        public int? AwardedBidId { get; set; }
        public string? MarketId { get; set; }
        
        public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    }
}
