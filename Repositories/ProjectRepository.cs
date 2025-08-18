using Microsoft.EntityFrameworkCore;
using sigao.api.Interfaces;
using sigao.api.Data;
using sigao.api.Models;
using System.Linq.Expressions;
using sigao.api.DTOs;

namespace sigao.api.Repositories
{
    public class ProjectRepository : Repository<Project>, IProjectRepository
    {
        public ProjectRepository(AppDbContext context) : base(context)
        {
        }

        public override async Task<IEnumerable<Project>> GetAllAsync()
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include(p => p.History.OrderByDescending(h => h.Timestamp)) // Sort History by Date descending
                .Include("History.User")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .ToListAsync();
        }

        public async Task<IEnumerable<ProjectKpiDto>> GetProjectsForKpis()
        {
            return await _dbSet
                .Select(p => new ProjectKpiDto
                {
                    Id = p.Id,
                    DirectionId = p.ProjectMaster != null && p.ProjectMaster.Division != null ? p.ProjectMaster.Division.DirectionId : null,
                    Stage = p.Stage,
                    EstimatedBudget = p.Dao.EstimatedBudget,
                    RevisionsCount = p.Dao.Revisions.Count
                })
                .ToListAsync();
        }

        public override async Task<Project?> GetByIdAsync(string id)
        {
            return await _dbSet.AsNoTracking()
                .Include("ProjectMaster")
                .Include("History")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public override async Task<IEnumerable<Project>> FindAsync(Expression<Func<Project, bool>> predicate)
        {
            return await _dbSet
                .Where(predicate)
                .ToListAsync();
        }

        public override async Task<Project> AddAsync(Project entity)
        {
            await _dbSet.AddAsync(entity);
            await _context.SaveChangesAsync();

            return await _context.Projects
                .Include("History")
                .Include("History.User")
                .FirstOrDefaultAsync(x => x.Id == entity.Id) ?? entity;
        }

        public override async Task<Project> UpdateAsync(Project entity)
        {
            _dbSet.Update(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<IEnumerable<Project>> GetByProjectMasterAsync(string projectMasterId)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Where(p => p.ProjectMasterId == projectMasterId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByInitiatorAsync(string initiatorId)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Where(p => p.InitiatorId == initiatorId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByDivisionAsync(string divisionId)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Where(p => p.Initiator != null && p.Initiator.DivisionId == divisionId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByDirectionAsync(string directionId)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Where(p => p.Initiator != null &&
                           p.Initiator.Division != null &&
                           p.Initiator.Division.DirectionId == directionId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Project>> GetByStageAsync(string stage)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Where(p => p.Stage == stage)
                .ToListAsync();
        }

        public async Task<Project?> GetWithDetailsAsync(string id)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Include("Bids")
                .Include("History")
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<IEnumerable<Project>> GetByDirectionAndDivisionAsync(string directionId, string divisionId)
        {
            return await _dbSet
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .Where(p => p.Initiator != null &&
                           p.Initiator.Division != null &&
                           p.Initiator.Division.DirectionId == directionId &&
                           p.Initiator.DivisionId == divisionId)
                .ToListAsync();
        }
        
        public async Task<IEnumerable<Project>> GetByUserAccessAsync(string userId)
        {
            // Get all access records for the user
            var userAccessList = await _context.UserProjectAccess
                .Where(ua => ua.UserId == userId)
                .ToListAsync();

            if (!userAccessList.Any())
                return new List<Project>();

            // Build a list of direction and division IDs the user has access to
            var directionIds = userAccessList
                .Where(ua => ua.DirectionId != null && ua.DivisionId == null) // Direction-level access
                .Select(ua => ua.DirectionId)
                .Distinct()
                .ToList();

            var divisionIds = userAccessList
                .Where(ua => ua.DivisionId != null) // Division-level access
                .Select(ua => ua.DivisionId)
                .Distinct()
                .ToList();

            // Get projects based on user's access
            var query = _dbSet.AsQueryable();

            // Add conditions for direction-level access
            // Using the project's direct DirectionId field
            if (directionIds.Any())
            {
                query = query.Where(p => directionIds.Contains(p.DirectionId));
            }

            // Add conditions for division-level access
            // Using the project's direct DivisionId field
            if (divisionIds.Any())
            {
                query = query.Where(p => divisionIds.Contains(p.DivisionId));
            }

            // If no conditions were added, user has no project access
            if (!directionIds.Any() && !divisionIds.Any())
                return new List<Project>();

            return await query
                .Include("ProjectMaster")
                .Include("Initiator")
                .Include("Initiator.Division")
                .Include("Initiator.Division.Direction")
                .ToListAsync();
        }
    }
}