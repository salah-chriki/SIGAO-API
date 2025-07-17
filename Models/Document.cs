using System.ComponentModel.DataAnnotations.Schema;

public class Document : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public long Size { get; set; }
    public string Category { get; set; } = string.Empty;
    public string DocumentableId { get; set; } = string.Empty;
    public string DocumentableType { get; set; } = string.Empty;
} 