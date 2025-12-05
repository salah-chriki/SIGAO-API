using System;
using System.Collections.Generic;

public class Dao
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Stage { get; set; } = "ELABORATION";
    public DateTime ExpectedLaunchDate { get; set; }
    public string? Reference { get; set; }
    public bool? IsPublished { get; set; }
    public bool? CommissionTransmission { get; set; }
    public bool? DaoSigned { get; set; }
    public ICollection<Revision> Revisions { get; set; } = new List<Revision>();
    public ICollection<sigao.api.Models.Lot> Lots { get; set; } = new List<sigao.api.Models.Lot>();
}