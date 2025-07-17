public class Contract
{
    public string ProjectId { get; set; } = string.Empty;
    public Project? Project { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool SignedByST { get; set; }

    public bool? BudgetApproved { get; set; }
    public bool? MarketApproved { get; set; }
    public bool? MarketVisa { get; set; }
    public bool? ApprovalNotified { get; set; }
    public bool? PrestataireSigned { get; set; }

    public string? FinalGuaranteeUrl { get; set; }
    public string? ServiceOrderUrl { get; set; }
}