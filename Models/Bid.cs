namespace sigao.api.Models
{
    public class Bid : BaseEntity
    {
        public string CompanyName { get; set; } = string.Empty;
        public string TaxId { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string ExecutionTimeframe { get; set; } = string.Empty;
        public DateTime SubmissionDate { get; set; }
        public string Observations { get; set; } = string.Empty;
        
        // FK to Lot
        public string LotId { get; set; } = string.Empty;
        public Lot? Lot { get; set; }
    }
}