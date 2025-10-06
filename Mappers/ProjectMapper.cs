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
            dto.Name = project.Name;
            dto.InitiatorId = project.InitiatorId;
            dto.InitiatorName = project.Initiator?.FullName;
            dto.Stage = project.Stage;
            dto.AwardedBidId = project.AwardedBidId;
            dto.DirectionId = project.DirectionId ?? string.Empty;
            dto.DirectionAbbreviation = project.Direction?.Abbreviation ?? string.Empty;
            dto.DivisionId = project.DivisionId ?? string.Empty;
            dto.DivisionAbbreviation = project.Division?.Abbreviation ?? string.Empty;
            dto.Bids = project.Bids;
            dto.Dao = project.Dao;
            dto.History = ProjectHistoryMapper.ToDtos(project.History).ToList();    
            dto.Contract = project.Contract;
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
            project.Name = dto.Name;
            project.InitiatorId = dto.InitiatorId;
            project.Stage = dto.Stage;
            project.AwardedBidId = dto.AwardedBidId;
            // project.DirectionId and DivisionId are not in Project model, skip
            project.Dao = dto.Dao;
            project.Bids = dto.Bids;
            project.History = ProjectHistoryMapper.ToModelList(dto.History,dto.Id) ;
            project.Contract = dto.Contract;
            project.CreatedAt = dto.CreatedAt;
            project.UpdatedAt = dto.UpdatedAt;
            return project;
        }

        public static ProjectSummaryDto ToAProjectSummaryDto(Project project)
        {
            if (project == null) throw new ArgumentNullException(nameof(project));
            
            var awardedBid = project.AwardedBidId.HasValue 
                ? project.Bids.FirstOrDefault(b => b.Id == project.AwardedBidId.Value)
                : null;

            return new ProjectSummaryDto
            {
                Id = project.Id,
                Name = project.Name,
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
                Stage = project.Stage,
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
                    EstimatedBudget = project.Dao.EstimatedBudget,
                    ExpectedLaunchDate = project.Dao.ExpectedLaunchDate,
                    DocumentsCount = project.Dao.Revisions?.Count ?? 0
                },
                AwardedBid = awardedBid != null ? new AwardedBidDto
                {
                    Id = awardedBid.Id.ToString(),
                    CompanyName = awardedBid.CompanyName
                } : null,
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
                Name = project.Name,
                Stage = project.Stage,
                InitiatorName = project.Initiator?.FullName ?? string.Empty,
                CreatedAt = project.CreatedAt,
                ProjectMasterId = project.ProjectMasterId,
                Dao = new DaoInfoDto
                {
                    Reference = project.Dao.Reference,
                    EstimatedBudget = project.Dao.EstimatedBudget,
                    ExpectedLaunchDate = project.Dao.ExpectedLaunchDate,
                    DocumentsCount = project.Dao.Revisions?.Count ?? 0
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
                Name = project.Name,
                InitiatorId = project.InitiatorId ?? string.Empty,
                InitiatorName = project.Initiator?.FullName ?? string.Empty,
                DivisionId = project.ProjectMaster?.DivisionId ?? string.Empty,
                DirectionId = project.ProjectMaster?.Division?.DirectionId ?? string.Empty,
                Stage = project.Stage,
                Dao = project.Dao,
                Bids = project.Bids,
                AwardedBidId = project.AwardedBidId?.ToString(),
                Contract = project.Contract,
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