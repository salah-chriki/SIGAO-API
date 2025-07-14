using System;

public class Bid : BaseEntity
{
    public string ProjectId { get; set; } = string.Empty;
    public Project? Project { get; set; }

    public string CompanyName { get; set; } = string.Empty;
    public string TaxId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string ExecutionTimeframe { get; set; } = string.Empty;
    public DateTime SubmissionDate { get; set; }
    public string Observations { get; set; } = string.Empty;
} 