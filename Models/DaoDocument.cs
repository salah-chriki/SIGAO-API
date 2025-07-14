using System.ComponentModel.DataAnnotations.Schema;

public class DaoDocument
{
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public long Size { get; set; }
    public string Category { get; set; } = string.Empty;
} 