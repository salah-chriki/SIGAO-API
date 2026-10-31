using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Mappers
{
    public static class ProjectMapper
    {
        public static ProjectDto ToDto(Project project)
        {
            return ToDto(project, null);
        }
        
        public static ProjectDto ToDto(Project project, IEnumerable<Revision>? revisions)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));
            var dto = new ProjectDto();
            dto.Id = project.Id;
            dto.ProjectMasterId = project.ProjectMasterId;            
            dto.InitiatorId = project.InitiatorId;
            dto.InitiatorName = project.Initiator?.FullName;            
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
                    Title = project.Dao.Title,
                    Description = project.Dao.Description,
                    Stage = project.Dao.Stage,
                    Priority = project.Dao.Priority,
                    ExpectedLaunchDate = project.Dao.ExpectedLaunchDate,
                    Nature = project.Dao.Nature,
                    PassationMode = project.Dao.PassationMode,
                    Reference = project.Dao.Reference,
                    IsPublished = project.Dao.IsPublished,
                    CommissionTransmission = project.Dao.CommissionTransmission,
                    DaoSigned = project.Dao.DaoSigned,
                    // Lots mapping
                    Lots = project.Dao.Lots?.OrderBy(l => l.CreatedAt).ThenBy(l => l.Id, StringComparer.Ordinal).Select(l => new LotDto
                    {
                        Id = l.Id,
                        DaoId = l.DaoId,
                        LotNumber = l.LotNumber,
                        Title = l.Title,
                        Description = l.Description,
                        EstimatedBudget = l.EstimatedBudget,
                        AwardedBidId = l.AwardedBidId,
                        MarketId = l.MarketId,
                        Bids = l.Bids?.OrderBy(b => b.CreatedAt).ThenBy(b => b.Id, StringComparer.Ordinal).Select(b => new BidDto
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
                    }).ToList() ?? new List<LotDto>(),
                    // Include revisions if provided
                    Revisions = revisions?.Select(ToRevisionDto).ToList() ?? new List<RevisionDto>()
                };
                
                // Use provided markets, or fallback to extracting from lots
                var lotsMarkets = project.Dao.Lots
                        .Where(l => l.Market != null)
                        .Select(l => l.Market!)
                        .DistinctBy(m => m.Id)
                        .Select(ToMarketDto)
                        .ToList();
                dto.Markets = lotsMarkets;
            }

            dto.History = ProjectHistoryMapper.ToDtos(project.History).ToList();
            dto.CreatedAt = project.CreatedAt;
            dto.UpdatedAt = project.UpdatedAt;
            return dto;
        }
        
        public static MarketDto ToMarketDto(Market market)
        {
            return new MarketDto
            {
                Id = market.Id,
                Reference = market.Reference,
                Stage = market.Stage,
                CreatedAt = market.CreatedAt,
                UpdatedAt = market.UpdatedAt,
                Contract = market.Contract != null ? new ContractDto
                {
                    Content = market.Contract.Content,
                    SignedByST = market.Contract.SignedByST,
                    SignedByHolder = market.Contract.SignedByHolder,
                    OsNotificationDate = market.Contract.OsNotificationDate,
                    OsEffectiveDate = market.Contract.OsEffectiveDate,
                    BudgetApproved = market.Contract.BudgetApproved,
                    MarketApproved = market.Contract.MarketApproved,
                    MarketVisa = market.Contract.MarketVisa,
                    ApprovalNotified = market.Contract.ApprovalNotified,
                    PrestataireSigned = market.Contract.PrestataireSigned,
                    FinalGuaranteeUrl = market.Contract.FinalGuaranteeUrl,
                    ServiceOrderUrl = market.Contract.ServiceOrderUrl
                } : null,
                Lots = market.Lots?.OrderBy(l => l.CreatedAt).ThenBy(l => l.Id, StringComparer.Ordinal).Select(l => new LotDto
                {
                    Id = l.Id,
                    DaoId = l.DaoId,
                    LotNumber = l.LotNumber,
                    Title = l.Title,
                    Description = l.Description,
                    EstimatedBudget = l.EstimatedBudget,
                    AwardedBidId = l.AwardedBidId,
                    MarketId = l.MarketId,
                    Bids = l.Bids?.OrderBy(b => b.CreatedAt).ThenBy(b => b.Id, StringComparer.Ordinal).Select(b => new BidDto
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
        
        public static RevisionDto ToRevisionDto(Revision revision)
        {
            return new RevisionDto
            {
                Id = revision.Id,
                ReviewableId = revision.ReviewableId,
                ReviewableType = revision.ReviewableType,
                UserId = revision.UserId,
                UserName = revision.User?.FullName,
                From = revision.From,
                Comment = revision.Comment,
                Date = revision.Date,
                Treated = revision.Treated
            };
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
                Priority = dto.Dao.Priority,
                ExpectedLaunchDate = dto.Dao.ExpectedLaunchDate,
                Nature = dto.Dao.Nature,
                PassationMode = dto.Dao.PassationMode,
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
        
        /// <summary>
        /// Creates a new Project entity from CreateProjectDto
        /// </summary>
        public static Project FromCreateDto(CreateProjectDto dto)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));            
            
            var project = new Project
            {                
                ProjectMasterId = dto.ProjectMasterId,
                InitiatorId = dto.InitiatorId,
                DirectionId = dto.DirectionId,
                DivisionId = dto.DivisionId,                
                Dao = new Dao
                {
                    Title = dto.Dao.Title,
                    Description = dto.Dao.Description,
                    // a new DAO starts in ELABORATION; the column is not nullable (a missing stage was a 500)
                    Stage = string.IsNullOrWhiteSpace(dto.Dao.Stage) ? "ELABORATION" : dto.Dao.Stage,
                    Priority = dto.Dao.Priority,
                    ExpectedLaunchDate = dto.Dao.ExpectedLaunchDate,
                    Nature = dto.Dao.Nature,
                    PassationMode = dto.Dao.PassationMode,
                    Reference = dto.Dao.Reference,
                    IsPublished = dto.Dao.IsPublished,
                    CommissionTransmission = dto.Dao.CommissionTransmission,
                    DaoSigned = dto.Dao.DaoSigned,
                    Lots = dto.Dao.Lots.Select((l, index) => new Lot
                    {                        
                        LotNumber = l.LotNumber,
                        Title = l.Title,
                        Description = l.Description,
                        EstimatedBudget = l.EstimatedBudget
                    }).ToList()
                },
                History = dto.History.Select(h => new ProjectHistory
                {                    
                    UserId = h.UserId,
                    Details = h.Details, // Role is stored in Details
                    Action = h.Action,
                    Stage = h.Stage,
                    ActionDate = h.ActionDate,
                    Timestamp = h.Timestamp
                }).ToList()
            };
            
            return project;
        }

        public static ProjectSummaryDto ToProjectSummaryDto(ProjectSummaryRow row)
        {
            var hasDao = row.DaoId != null;
            return new ProjectSummaryDto
            {
                Id = row.Id,
                Name = row.DaoTitle ?? string.Empty,
                InitiatorId = row.InitiatorId ?? string.Empty,
                Initiator = new
                {
                    Name = row.InitiatorName ?? string.Empty,
                    Role = row.InitiatorRole ?? string.Empty
                },
                DirectionId = row.DirectionId ?? string.Empty,
                DirectionAbbreviation = row.DirectionAbbreviation ?? string.Empty,
                DivisionId = row.DivisionId ?? string.Empty,
                DivisionAbbreviation = row.DivisionAbbreviation ?? string.Empty,
                Stage = row.DaoStage ?? string.Empty,
                CreatedAt = row.CreatedAt,
                UpdatedAt = row.UpdatedAt,
                ProjectMasterId = row.ProjectMasterId,
                ProjectMaster = new
                {
                    Id = row.MasterId ?? string.Empty,
                    Title = row.MasterTitle ?? string.Empty
                },
                Dao = new DaoSummaryDto
                {
                    Reference = row.DaoReference,
                    EstimatedBudget = hasDao ? row.LotBudgets.Sum() : 0,
                    ExpectedLaunchDate = row.DaoExpectedLaunchDate ?? DateTime.MinValue,
                    DocumentsCount = 0,
                    LotsCount = hasDao ? row.LotBudgets.Count : 0
                },
                AwardedBid = null, // TODO: Get from Lot.AwardedBidId after multi-lot implementation
                Execution = null // TODO: Add execution status when Execution model is implemented
            };
        }

        public static DirectionDaoSummaryDto ToDirectionDaoSummaryDto(Project project)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));

            return new DirectionDaoSummaryDto
            {
                Id = project.Id,
                Name = project.Dao?.Title ?? string.Empty,
                Stage = project.Dao?.Stage ?? string.Empty,
                InitiatorName = project.Initiator?.FullName ?? string.Empty,
                CreatedAt = project.CreatedAt,
                ProjectMasterId = project.ProjectMasterId,
                Dao = new DaoInfoDto
                {
                    Reference = project.Dao?.Reference,
                    EstimatedBudget = project.Dao?.Lots?.Sum(l => l.EstimatedBudget) ?? 0,
                    ExpectedLaunchDate = project.Dao?.ExpectedLaunchDate ?? DateTime.MinValue,
                    DocumentsCount = 0,
                    LotsCount = project.Dao?.Lots?.Count() ?? 0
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
                Name = project.Dao?.Title ?? string.Empty,
                InitiatorId = project.InitiatorId ?? string.Empty,
                InitiatorName = project.Initiator?.FullName ?? string.Empty,
                DivisionId = project.ProjectMaster?.DivisionId ?? string.Empty,
                DirectionId = project.ProjectMaster?.Division?.DirectionId ?? string.Empty,
                Stage = project.Dao?.Stage ?? string.Empty,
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