using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Mappers
{
    public static class ProjectMapper
    {
        public static ProjectDto ToDto(Project project)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));
            var dto = new ProjectDto();
            dto.Id = project.Id;
            dto.ProjectMasterId = project.ProjectMasterId;
            // Name is now computed from Dao.Title in ProjectDto
            dto.InitiatorId = project.InitiatorId;
            dto.InitiatorName = project.Initiator?.FullName;
            // Stage is now in Dao
            dto.DirectionId = project.DirectionId ?? string.Empty;
            dto.DirectionAbbreviation = project.Direction?.Abbreviation ?? string.Empty;
            dto.DivisionId = project.DivisionId ?? string.Empty;
            dto.DivisionAbbreviation = project.Division?.Abbreviation ?? string.Empty;
            
            // Map Dao Entity to DaoDto (with null check)
            if (project.Dao != null)
            {
                dto.Dao = new DaoDto
                {
                    Id = project.Dao.Id,
                    ProjectId = project.Dao.ProjectId,
                    Title = project.Dao.Title,
                    Description = project.Dao.Description,
                    Stage = project.Dao.Stage,
                    ExpectedLaunchDate = project.Dao.ExpectedLaunchDate,
                    Reference = project.Dao.Reference,
                    IsPublished = project.Dao.IsPublished,
                    CommissionTransmission = project.Dao.CommissionTransmission,
                    DaoSigned = project.Dao.DaoSigned,
                    Lots = project.Dao.Lots?.Select(l => new LotDto
                    {
                        Id = l.Id,
                        DaoId = l.DaoId,
                        LotNumber = l.LotNumber,
                        Title = l.Title,
                        Description = l.Description,
                        EstimatedBudget = l.EstimatedBudget,
                        AwardedBidId = l.AwardedBidId,
                        MarketId = l.MarketId,
                        Bids = l.Bids?.Select(b => new BidDto
                        {
                            Id = b.Id,
                            LotId = b.LotId,
                            CompanyName = b.CompanyName,
                            TaxId = b.TaxId,
                            Amount = b.Amount,
                            ExecutionTimeframe = b.ExecutionTimeframe,
                            SubmissionDate = b.SubmissionDate,
                            Observations = b.Observations
                        }).ToList() ?? new List<BidDto>()
                    }).ToList() ?? new List<LotDto>()
                };
            }

            dto.History = ProjectHistoryMapper.ToDtos(project.History).ToList();
            dto.CreatedAt = project.CreatedAt;
            dto.UpdatedAt = project.UpdatedAt;
            return dto;
        }

        public static IEnumerable<ProjectDto> ToDtos(IEnumerable<Project> projects)
        {
            return projects.Select(ToDto);
        }

        public static Project ToModel(ProjectDto dto)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));
            var project = new Project();
            project.Id = dto.Id;
            project.ProjectMasterId = dto.ProjectMasterId;
            project.InitiatorId = dto.InitiatorId;
            
            // Map DaoDto back to Dao Entity
            project.Dao = new Dao
            {
                Id = dto.Dao.Id,
                ProjectId = project.Id,
                Title = dto.Dao.Title,
                Description = dto.Dao.Description,
                Stage = dto.Dao.Stage,
                ExpectedLaunchDate = dto.Dao.ExpectedLaunchDate,
                Reference = dto.Dao.Reference,
                IsPublished = dto.Dao.IsPublished,
                CommissionTransmission = dto.Dao.CommissionTransmission,
                DaoSigned = dto.Dao.DaoSigned,
                // Revisions are now polymorphic - not direct nav property
                Lots = dto.Dao.Lots.Select(l => new Lot
                {
                    Id = l.Id,
                    DaoId = dto.Dao.Id,
                    LotNumber = l.LotNumber,
                    Title = l.Title,
                    Description = l.Description,
                    EstimatedBudget = l.EstimatedBudget,
                    AwardedBidId = l.AwardedBidId,
                    MarketId = l.MarketId,
                    Bids = l.Bids.Select(b => new Bid
                    {
                        Id = b.Id,
                        LotId = l.Id,
                        CompanyName = b.CompanyName,
                        TaxId = b.TaxId,
                        Amount = b.Amount,
                        ExecutionTimeframe = b.ExecutionTimeframe,
                        SubmissionDate = b.SubmissionDate,
                        Observations = b.Observations
                    }).ToList()
                }).ToList()
            };

            project.History = ProjectHistoryMapper.ToModelList(dto.History, dto.Id);
            project.CreatedAt = dto.CreatedAt;
            project.UpdatedAt = dto.UpdatedAt;
            return project;
        }

        public static ProjectSummaryDto ToAProjectSummaryDto(Project project)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));

            return new ProjectSummaryDto
            {
                Id = project.Id,
                Name = project.Dao.Title, // Name is from Dao.Title
                InitiatorId = project.InitiatorId ?? string.Empty,
                Initiator = new
                {
                    Name = project.Initiator?.FullName ?? string.Empty,
                    Role = project.Initiator?.Role ?? string.Empty
                },
                DirectionId = project.DirectionId ?? string.Empty,
                DirectionAbbreviation = project.Direction?.Abbreviation ?? string.Empty,
                DivisionId = project.DivisionId ?? string.Empty,
                DivisionAbbreviation = project.Division?.Abbreviation ?? string.Empty,
                Stage = project.Dao.Stage,
                CreatedAt = project.CreatedAt,
                UpdatedAt = project.UpdatedAt,
                ProjectMasterId = project.ProjectMasterId,
                ProjectMaster = new
                {
                    Id = project.ProjectMaster?.Id ?? string.Empty,
                    Title = project.ProjectMaster?.Title ?? string.Empty
                },
                Dao = new DaoSummaryDto
                {
                    Reference = project.Dao.Reference,
                    EstimatedBudget = project.Dao.Lots.Sum(l => l.EstimatedBudget),
                    ExpectedLaunchDate = project.Dao.ExpectedLaunchDate,
                    DocumentsCount = 0 // TODO: Query revisions by ReviewableId
                },
                AwardedBid = null, // TODO: Get from Lot.AwardedBidId after multi-lot implementation
                Execution = null // TODO: Add execution status when Execution model is implemented
            };
        }

        public static IEnumerable<ProjectSummaryDto> ToProjectSummaryDtos(IEnumerable<Project> projects)
        {
            return projects.Select(ToAProjectSummaryDto);
        }

        public static DirectionDaoSummaryDto ToDirectionDaoSummaryDto(Project project)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));

            return new DirectionDaoSummaryDto
            {
                Id = project.Id,
                Name = project.Dao.Title, // Name is from Dao.Title
                Stage = project.Dao.Stage,
                InitiatorName = project.Initiator?.FullName ?? string.Empty,
                CreatedAt = project.CreatedAt,
                ProjectMasterId = project.ProjectMasterId,
                Dao = new DaoInfoDto
                {
                    Reference = project.Dao.Reference,
                    EstimatedBudget = project.Dao.Lots.Sum(l => l.EstimatedBudget),
                    ExpectedLaunchDate = project.Dao.ExpectedLaunchDate,
                    DocumentsCount = 0 // TODO: Query revisions by ReviewableId
                },
                Execution = null // TODO: Add execution status when Execution model is implemented
            };
        }

        public static IEnumerable<DirectionDaoSummaryDto> ToDirectionDaoSummaryDtos(IEnumerable<Project> projects)
        {
            return projects.Select(ToDirectionDaoSummaryDto);
        }

        public static DaoDetailSummaryDto ToDaoDetailSummaryDto(Project project)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));

            return new DaoDetailSummaryDto
            {
                Id = project.Id,
                Name = project.Dao.Title, // Name is from Dao.Title
                InitiatorId = project.InitiatorId ?? string.Empty,
                InitiatorName = project.Initiator?.FullName ?? string.Empty,
                DivisionId = project.ProjectMaster?.DivisionId ?? string.Empty,
                DirectionId = project.ProjectMaster?.Division?.DirectionId ?? string.Empty,
                Stage = project.Dao.Stage,
                Dao = project.Dao,
                Execution = null, // TODO: Add when Execution model is implemented
                Payment = null, // TODO: Add when Payment model is implemented
                History = project.History,
                CreatedAt = project.CreatedAt,
                UpdatedAt = project.UpdatedAt,
                ProjectMasterId = project.ProjectMasterId
            };
        }
    }
}