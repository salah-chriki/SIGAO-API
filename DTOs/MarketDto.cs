using sigao.api.Models;

namespace sigao.api.DTOs
{
    public class MarketDto
    {
        public string Id { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public string Stage { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        
        public Contract? Contract { get; set; }
        public ICollection<LotDto> Lots { get; set; } = new List<LotDto>();
    }
}
