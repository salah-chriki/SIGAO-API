using System.ComponentModel.DataAnnotations.Schema;

public class Revision
{
    public string UserId { get; set; } = string.Empty;
    public string From { get; set; } = string.Empty; // This will hold UserRole | "SM" | "CE"
    public string Comment { get; set; } = string.Empty;
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public bool Treated { get; set; } = false;
}