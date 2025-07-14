using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

public class Project : BaseEntity
{
    public string ProjectMasterId { get; set; } = string.Empty;
    public ProjectMaster? ProjectMaster { get; set; }

    public string Name { get; set; } = string.Empty;

    [ForeignKey("Initiator")]
    public string InitiatorId { get; set; } = string.Empty;
    public User? Initiator { get; set; }

    public string Stage { get; set; } = string.Empty;

    [ForeignKey("Division")]
    public string DivisionId { get; set; } = string.Empty;

    [ForeignKey("Direction")]
    public string DirectionId { get; set; } = string.Empty;

    public ICollection<Dao> Daos { get; set; } = new List<Dao>();

    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    public string? AwardedBidId { get; set; }

    public Contract? Contract { get; set; }
    public Execution? Execution { get; set; }
    public Payment? Payment { get; set; }

    public ICollection<ProjectHistory> History { get; set; } = new List<ProjectHistory>();
} 