using System.ComponentModel.DataAnnotations.Schema;

public class Revision
{
    public string UserId { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
} 