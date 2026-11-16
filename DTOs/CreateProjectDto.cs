using System.ComponentModel.DataAnnotations;

namespace sigao.api.DTOs
{
    /// <summary>
    /// DTO for creating a new project
    /// </summary>
    public class CreateProjectDto
    {
        [Required]
        public string ProjectMasterId { get; set; } = string.Empty;

        [Required]
        public string InitiatorId { get; set; } = string.Empty;

        public string? DivisionId { get; set; }

        public string? DirectionId { get; set; }

        [Required]
        public CreateDaoDto Dao { get; set; } = new CreateDaoDto();

        public List<CreateProjectHistoryDto> History { get; set; } = [];
    }

    /// <summary>
    /// DTO for creating a DAO within a project
    /// </summary>
    public class CreateDaoDto
    {
        [Required(ErrorMessage = "Le titre de l’appel d’offres est obligatoire.")]
        [MaxLength(200, ErrorMessage = "Le titre ne peut pas dépasser 200 caractères.")]
        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public decimal EstimatedBudget { get; set; }

        public DateTime ExpectedLaunchDate { get; set; }

        public string? Reference { get; set; }

        public string? Stage { get; set; }

        public string Priority { get; set; } = string.Empty;

        public string Nature { get; set; } = string.Empty;

        public string PassationMode { get; set; } = string.Empty;

        public bool? IsPublished { get; set; }

        public bool? CommissionTransmission { get; set; }

        public bool? DaoSigned { get; set; }

        [MinLength(1, ErrorMessage = "Le DAO doit comporter au moins un lot.")]
        public List<CreateLotDto> Lots { get; set; } = [];
    }

    /// <summary>
    /// DTO for creating a lot within a DAO
    /// </summary>
    public class CreateLotDto
    {
        public string LotNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le titre du lot est obligatoire.")]
        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "99999999999999", ErrorMessage = "Le montant estimé du lot doit être supérieur à 0.", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
        public decimal EstimatedBudget { get; set; }
    }

    /// <summary>
    /// DTO for creating project history entry
    /// </summary>
    public class CreateProjectHistoryDto
    {
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        public string UserId { get; set; } = string.Empty;

        public string Details { get; set; } = string.Empty;

        public string Action { get; set; } = string.Empty;

        public string Stage { get; set; } = string.Empty;

        // unset: the server's clock (ProjectsController.AuthorCreationHistory)
        public DateTime ActionDate { get; set; }
    }
}
