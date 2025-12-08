using sigao.api.Models;

namespace sigao.api.DTOs
{
    public class LotDto
    {
        public string Id { get; set; } = string.Empty;
        public string DaoId { get; set; } = string.Empty;
        public string LotNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal EstimatedBudget { get; set; }
        public string? AwardedBidId { get; set; }
        public string? MarketId { get; set; }
        
        public ICollection<BidDto> Bids { get; set; } = new List<BidDto>();
    }
    
    public class BidDto
    {
        public string Id { get; set; } = string.Empty;
        public string LotId { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string TaxId { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string ExecutionTimeframe { get; set; } = string.Empty;
        public DateTime SubmissionDate { get; set; }
        public string Observations { get; set; } = string.Empty;
    }
}
