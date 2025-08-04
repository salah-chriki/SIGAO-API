public class Bid
{
    public int Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string TaxId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string ExecutionTimeframe { get; set; } = string.Empty;
    public DateTime SubmissionDate { get; set; }
    public string Observations { get; set; } = string.Empty;
}