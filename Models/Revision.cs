using System.ComponentModel.DataAnnotations.Schema;

namespace sigao.api.Models
{
    public class Revision : BaseEntity
    {
        public string DaoId { get; set; } = string.Empty; // FK to Dao
        public Dao? Dao { get; set; }
        
        public string UserId { get; set; } = string.Empty;
        public string From { get; set; } = string.Empty; // UserRole | "SM" | "CE"
        public string Comment { get; set; } = string.Empty;
        public DateTime Date { get; set; } = DateTime.UtcNow;
        public bool Treated { get; set; } = false;
    }
}