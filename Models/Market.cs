namespace sigao.api.Models
{
    public class Market : BaseEntity
    {
        public string? Reference { get; set; } = string.Empty;
        public string Stage { get; set; } = "CONTRACTING";
        
        public ICollection<Lot> Lots { get; set; } = new List<Lot>();
        public Contract Contract { get; set; } = new Contract();
    }
}
