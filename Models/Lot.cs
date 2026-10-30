namespace sigao.api.Models
{
    public class Lot : BaseEntity
    {
        public string DaoId { get; set; } = string.Empty; // FK to Dao
        public Dao? Dao { get; set; }
        
        public string LotNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal EstimatedBudget { get; set; }
        
        public string? AwardedBidId { get; set; } // Now string (BaseEntity Id)
        public string? MarketId { get; set; }
        public Market? Market { get; set; }  // Navigation property
        
        public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    }
}

