using System.ComponentModel.DataAnnotations.Schema;

public class Revision : BaseEntity
{
    public int DaoId { get; set; }
    public Dao Dao { get; set; } = null!;
    public string UserId { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
} 