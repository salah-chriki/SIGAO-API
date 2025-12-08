using System.ComponentModel.DataAnnotations;

namespace sigao.api.Models
{
    /// <summary>
    /// Revision - polymorphic entity that can be attached to Dao, Market, or other entities.
    /// Uses ReviewableType + ReviewableId pattern for flexibility.
    /// </summary>
    public class Revision : BaseEntity
    {        
        public string ReviewableId { get; set; } = string.Empty; // FK to parent entity
        public string ReviewableType { get; set; } = string.Empty; // "Dao", "Market", etc.
        public string UserId { get; set; } = string.Empty;
        public User? User { get; set; }
        public string From { get; set; } = string.Empty; // UserRole | "SM" | "CE"
        public string Comment { get; set; } = string.Empty;
        public DateTime Date { get; set; } = DateTime.UtcNow;
        public bool Treated { get; set; } = false;
    }
    
    /// <summary>
    /// Constants for ReviewableType values
    /// </summary>
    public static class ReviewableTypes
    {
        public const string Dao = "Dao";
        public const string Market = "Market";
    }
}