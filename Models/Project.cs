using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

public class Project : BaseEntity
{
    public string ProjectMasterId { get; set; } = string.Empty;
    public ProjectMaster? ProjectMaster { get; set; }

    public string Name { get; set; } = string.Empty;

    public string InitiatorId { get; set; } = string.Empty;
    public User? Initiator { get; set; }

    public string Stage { get; set; } = string.Empty;
    public Direction? Direction { get; set; }
    public string DirectionId { get; set; } = string.Empty;
    public Division? Division { get; set; }
    public string DivisionId { get; set; } = string.Empty;

    public string? DaoId { get; set; }
    public Dao? Dao { get; set; }
    public string? AwardedBidId { get; set; }
    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    public ICollection<ProjectHistory> History { get; set; } = new List<ProjectHistory>();

    // public Contract? Contract { get; set; }
    // public Execution? Execution { get; set; }
    // public Payment? Payment { get; set; }
} 