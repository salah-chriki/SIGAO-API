using System;
using System.Collections.Generic;

public class Dao : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal EstimatedBudget { get; set; }
    public DateTime ExpectedLaunchDate { get; set; }
    public string? Reference { get; set; }
    public bool? IsPublished { get; set; }
    public bool? CommissionTransmission { get; set; }
    public bool? DaoSigned { get; set; }
    public ICollection<Revision> Revisions { get; set; } = new List<Revision>();
} 