namespace sigao.api.Models
{
    public class Project : BaseEntity
    {
        public string? ProjectMasterId { get; set; } = string.Empty;
        public ProjectMaster? ProjectMaster { get; set; }

        public string? InitiatorId { get; set; } = string.Empty;
        public User? Initiator { get; set; }

        public string? DirectionId { get; set; } = string.Empty;
        public Direction? Direction { get; set; }

        public string? DivisionId { get; set; } = string.Empty;
        public Division? Division { get; set; }

        public Dao? Dao { get; set; }

        public List<ProjectHistory> History { get; set; } = [];

        /// <summary>
        /// SQL Server rowversion, changed by the database on every write to the row. PATCH /api/projects/{id} writes
        /// the row each time, so this is the dossier's version: a save made from an older copy is refused with 409
        /// instead of silently overwriting what another user (or the same user's first click) just saved.
        /// </summary>
        [System.ComponentModel.DataAnnotations.Timestamp]
        public byte[] RowVersion { get; set; } = [];
    }
}
