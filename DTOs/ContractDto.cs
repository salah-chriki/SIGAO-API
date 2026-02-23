namespace sigao.api.DTOs
{
    public class ContractDto
    {
        public string Content { get; set; } = string.Empty;
        public bool SignedByST { get; set; }
        public bool? SignedByHolder { get; set; }
        public DateTime? OsNotificationDate { get; set; }
        public DateTime? OsEffectiveDate { get; set; }
        public bool? BudgetApproved { get; set; }
        public bool? MarketApproved { get; set; }
        public bool? MarketVisa { get; set; }
        public bool? ApprovalNotified { get; set; }
        public bool? PrestataireSigned { get; set; }
        public string? FinalGuaranteeUrl { get; set; }
        public string? ServiceOrderUrl { get; set; }
    }
}
