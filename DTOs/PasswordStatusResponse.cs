namespace sigao.api.DTOs
{
    public class PasswordStatusResponse
    {
        public DateTime? PasswordLastChanged { get; set; }
        public double DaysUntilExpiration { get; set; }
        public bool IsExpired { get; set; }
        public bool NeedsChange { get; set; }
        public bool Warning { get; set; }
    }
}
