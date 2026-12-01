using sigao.api.DTOs;
using sigao.api.Models;
using sigao.api.Interfaces;
using sigao.api.Data;
using sigao.api.Exceptions;

namespace sigao.api.Services
{

    public class ProjectPropertiesService : IProjectPropertiesService
    {
        private readonly ILogger<ProjectPropertiesService> _logger;
        private readonly IBidManager _bidManager;
        private readonly AppDbContext _context;

        public ProjectPropertiesService(ILogger<ProjectPropertiesService> logger, IBidManager bidManager, AppDbContext context)
        {
            _logger = logger;
            _bidManager = bidManager;
            _context = context;
        }

        public void UpdateProjectProperties(Project project, ProjectDto projectDto)
        {
            _logger.LogInformation("Updating properties for project {ProjectId}", project.Id);

            project.ProjectMasterId = projectDto.ProjectMasterId;
            project.InitiatorId = projectDto.InitiatorId;

            // Update DAO properties
            if (project.Dao != null)
            {
                project.Dao.Title = projectDto.Dao.Title;
                project.Dao.Description = projectDto.Dao.Description;
                project.Dao.Stage = projectDto.Dao.Stage;
                project.Dao.ExpectedLaunchDate = projectDto.Dao.ExpectedLaunchDate;

                project.Dao.Priority = projectDto.Dao.Priority;
                project.Dao.Nature = projectDto.Dao.Nature;
                project.Dao.PassationMode = projectDto.Dao.PassationMode;

                if (projectDto.Dao.Reference == "AUTO_GENERATE")
                {
                    var generatedReference = GenerateDaoReference();
                    project.Dao.Reference = generatedReference;
                    projectDto.Dao.Reference = generatedReference; // Sync back to DTO for history
                }
                else
                {
                    var reference = projectDto.Dao.Reference?.Trim();
                    if (!string.IsNullOrEmpty(reference) && reference != project.Dao.Reference)
                        EnsureDaoReferenceFree(reference, project.Dao.Id);
                    project.Dao.Reference = reference;
                }
                project.Dao.IsPublished = projectDto.Dao.IsPublished;
                project.Dao.CommissionTransmission = projectDto.Dao.CommissionTransmission;
                project.Dao.DaoSigned = projectDto.Dao.DaoSigned;

                // Update Lots and their Bids
                UpdateLots(project, projectDto);

                // Update Revisions (polymorphic - linked via ReviewableId)
                UpdateRevisions(project.Dao.Id, projectDto.Dao.Revisions);

                // Update Markets (via lots - each lot can reference a market)
                UpdateMarkets(project.Dao.Lots, projectDto.Markets);
            }

            _logger.LogInformation("Successfully updated properties for project {ProjectId}", project.Id);
        }

        // References are unique (audit R17): a reference another DAO / market already uses is refused with 409
        private void EnsureDaoReferenceFree(string reference, string daoId)
        {
            var other = _context.Set<Dao>().Where(d => d.Id != daoId && d.Reference == reference).Select(d => d.Title).FirstOrDefault();
            if (other != null)
                throw new ReferenceConflictException($"La référence « {reference} » est déjà utilisée par le DAO « {other} ».");
        }

        private void EnsureMarketReferenceFree(string reference, string? marketId)
        {
            if (_context.Set<Market>().Any(m => m.Id != marketId && m.Reference == reference))
                throw new ReferenceConflictException($"La référence de marché « {reference} » est déjà utilisée par un autre marché.");
        }

        // count+1 collides after a deletion or a manual reference: take the next number that is actually free
        private string GenerateDaoReference()
        {
            var currentYear = DateTime.Now.Year;
            var yearSuffix = $"/{currentYear}";

            var n = _context.Set<Dao>()
                .Count(d => d.Reference != null && d.Reference.EndsWith(yearSuffix)) + 1;
            while (_context.Set<Dao>().Any(d => d.Reference == $"{n:D2}/{currentYear}")) n++;

            return $"{n:D2}/{currentYear}";
        }

        private string GenerateMarketReference()
        {
            var currentYear = DateTime.Now.Year;
            var yearSuffix = $"/{currentYear}";

            var n = _context.Set<Market>()
                .Count(m => m.Reference != null && m.Reference.EndsWith(yearSuffix)) + 1;
            while (_context.Set<Market>().Any(m => m.Reference == $"{n:D2}/{currentYear}")) n++;

            return $"{n:D2}/{currentYear}";
        }

        private void UpdateLots(Project project, ProjectDto projectDto)
        {
            if (projectDto.Dao.Lots == null || project.Dao == null) return;

            var existingLots = project.Dao.Lots.ToDictionary(l => l.Id);
            var incomingLots = projectDto.Dao.Lots.ToList();

            // Refuse before changing anything. A lot sent with an id this DAO does not have used to be skipped while
            // the real lot, absent from the request, was deleted with its bids; and a negative budget was stored.
            var foreignLot = incomingLots.FirstOrDefault(l => !string.IsNullOrEmpty(l.Id) && !existingLots.ContainsKey(l.Id));
            if (foreignLot != null)
                throw new ArgumentException($"Lot '{foreignLot.Id}' does not belong to this project");
            var negativeLot = incomingLots.FirstOrDefault(l => l.EstimatedBudget < 0);
            if (negativeLot != null)
                throw new ArgumentException($"Lot '{negativeLot.LotNumber}' has a negative estimated budget");
            var incomingLotIds = incomingLots
                .Where(l => !string.IsNullOrEmpty(l.Id))
                .Select(l => l.Id)
                .ToHashSet();

            // 1. Remove Lots - use DbContext to actually delete, not just orphan
            var lotsToRemove = existingLots.Keys.Where(id => !incomingLotIds.Contains(id)).ToList();
            foreach (var id in lotsToRemove)
            {
                var lotToRemove = existingLots[id];
                _context.Set<Lot>().Remove(lotToRemove);  // Actually delete from DB
                project.Dao.Lots.Remove(lotToRemove);
                _logger.LogInformation("Removed Lot {LotNumber} from Project {ProjectId}", lotToRemove.LotNumber, project.Id);
            }

            // 2. Add or Update Lots
            foreach (var incomingLotDto in incomingLots)
            {
                Lot? lotToUpdate;
                if (string.IsNullOrEmpty(incomingLotDto.Id))
                {
                    // New Lot
                    lotToUpdate = new Lot
                    {
                        DaoId = project.Dao.Id,
                        LotNumber = incomingLotDto.LotNumber,
                        Title = incomingLotDto.Title,
                        Description = incomingLotDto.Description,
                        EstimatedBudget = incomingLotDto.EstimatedBudget,
                        MarketId = incomingLotDto.MarketId,
                        AwardedBidId = incomingLotDto.AwardedBidId
                    };
                    project.Dao.Lots.Add(lotToUpdate);
                    _logger.LogInformation("Added new Lot {LotNumber} to Project {ProjectId}", incomingLotDto.LotNumber, project.Id);
                }
                else if (existingLots.TryGetValue(incomingLotDto.Id, out lotToUpdate))
                {
                    // Update existing Lot
                    lotToUpdate.LotNumber = incomingLotDto.LotNumber;
                    lotToUpdate.Title = incomingLotDto.Title;
                    lotToUpdate.Description = incomingLotDto.Description;
                    lotToUpdate.EstimatedBudget = incomingLotDto.EstimatedBudget;
                    lotToUpdate.MarketId = incomingLotDto.MarketId;
                    lotToUpdate.AwardedBidId = incomingLotDto.AwardedBidId;
                }
                else
                {
                    continue;
                }

                // Sync Bids for this Lot
                _bidManager.UpdateLotBids(lotToUpdate, incomingLotDto);
            }
        }

        private void UpdateRevisions(string daoId, ICollection<RevisionDto>? revisionDtos)
        {
            if (revisionDtos == null || revisionDtos.Count == 0) return;

            // Get existing revisions for this DAO
            var existingRevisions = _context.Set<Revision>()
                .Where(r => r.ReviewableId == daoId && r.ReviewableType == ReviewableTypes.Dao)
                .ToDictionary(r => r.Id);

            var incomingRevisionIds = revisionDtos
                .Where(r => !string.IsNullOrEmpty(r.Id))
                .Select(r => r.Id!)
                .ToHashSet();

            // 1. Delete revisions that are no longer in the incoming list
            var revisionsToRemove = existingRevisions.Keys.Where(id => !incomingRevisionIds.Contains(id)).ToList();
            foreach (var id in revisionsToRemove)
            {
                var revisionToRemove = existingRevisions[id];
                _context.Set<Revision>().Remove(revisionToRemove);
                _logger.LogInformation("Removed Revision {RevisionId} from DAO {DaoId}", id, daoId);
            }

            // 2. Add or Update revisions
            foreach (var revDto in revisionDtos)
            {
                if (string.IsNullOrEmpty(revDto.Id))
                {
                    // New revision
                    var newRevision = new Revision
                    {
                        ReviewableId = daoId,
                        ReviewableType = ReviewableTypes.Dao,
                        UserId = revDto.UserId,
                        From = revDto.From,
                        Comment = revDto.Comment,
                        Date = revDto.Date,
                        Treated = revDto.Treated
                    };
                    _context.Set<Revision>().Add(newRevision);
                    _logger.LogInformation("Added new Revision for DAO {DaoId} by User {UserId}", daoId, revDto.UserId);
                }
                else if (existingRevisions.TryGetValue(revDto.Id, out var existingRev))
                {
                    // Update existing revision
                    existingRev.From = revDto.From;
                    existingRev.Comment = revDto.Comment;
                    existingRev.Date = revDto.Date;
                    existingRev.Treated = revDto.Treated;
                    _logger.LogInformation("Updated Revision {RevisionId} for DAO {DaoId}", revDto.Id, daoId);
                }
            }
        }

        private void UpdateMarkets(ICollection<Lot> lots, ICollection<MarketDto>? marketDtos)
        {
            if (marketDtos == null || marketDtos.Count == 0) return;

            // Get existing markets referenced by these lots
            var existingMarketIds = lots
                .Where(l => !string.IsNullOrEmpty(l.MarketId))
                .Select(l => l.MarketId!)
                .Distinct()
                .ToList();

            var existingMarkets = _context.Set<Market>()
                .Where(m => existingMarketIds.Contains(m.Id))
                .ToDictionary(m => m.Id);

            foreach (var marketDto in marketDtos)
            {
                if (string.IsNullOrEmpty(marketDto.Id))
                {
                    var newReference = marketDto.Reference == "AUTO_GENERATE"
                        ? GenerateMarketReference()
                        : marketDto.Reference?.Trim();
                    if (!string.IsNullOrEmpty(newReference))
                        EnsureMarketReferenceFree(newReference, null);

                    // Create new market
                    var newMarket = new Market
                    {
                        Reference = newReference,
                        Stage = marketDto.Stage,
                        Contract = new Contract
                        {
                            Content = marketDto.Contract?.Content ?? string.Empty,
                            SignedByST = marketDto.Contract?.SignedByST ?? false,
                            SignedByHolder = marketDto.Contract?.SignedByHolder,
                            OsNotificationDate = marketDto.Contract?.OsNotificationDate,
                            OsEffectiveDate = marketDto.Contract?.OsEffectiveDate,
                            BudgetApproved = marketDto.Contract?.BudgetApproved,
                            MarketApproved = marketDto.Contract?.MarketApproved,
                            MarketVisa = marketDto.Contract?.MarketVisa,
                            ApprovalNotified = marketDto.Contract?.ApprovalNotified,
                            PrestataireSigned = marketDto.Contract?.PrestataireSigned,
                            FinalGuaranteeUrl = marketDto.Contract?.FinalGuaranteeUrl,
                            ServiceOrderUrl = marketDto.Contract?.ServiceOrderUrl
                        }
                    };
                    _context.Set<Market>().Add(newMarket);
                    _logger.LogInformation("Created new Market with Reference {Reference}", marketDto.Reference);

                    // Update lots that should reference this new market (by matching lot IDs in marketDto.Lots)
                    if (marketDto.Lots != null)
                    {
                        foreach (var lotDto in marketDto.Lots)
                        {
                            var lot = lots.FirstOrDefault(l => l.Id == lotDto.Id);
                            if (lot != null)
                            {
                                lot.MarketId = newMarket.Id;
                            }
                        }
                    }
                }
                else if (existingMarkets.TryGetValue(marketDto.Id, out var existingMarket))
                {
                    // Update existing market
                    var reference = marketDto.Reference == "AUTO_GENERATE"
                        ? GenerateMarketReference()
                        : marketDto.Reference?.Trim();
                    if (!string.IsNullOrEmpty(reference) && reference != existingMarket.Reference)
                        EnsureMarketReferenceFree(reference, existingMarket.Id);
                    existingMarket.Reference = reference;
                    existingMarket.Stage = marketDto.Stage;

                    // Update contract
                    if (marketDto.Contract != null)
                    {
                        existingMarket.Contract.Content = marketDto.Contract.Content;
                        existingMarket.Contract.SignedByST = marketDto.Contract.SignedByST;
                        existingMarket.Contract.SignedByHolder = marketDto.Contract.SignedByHolder;
                        existingMarket.Contract.OsNotificationDate = marketDto.Contract.OsNotificationDate;
                        existingMarket.Contract.OsEffectiveDate = marketDto.Contract.OsEffectiveDate;
                        existingMarket.Contract.BudgetApproved = marketDto.Contract.BudgetApproved;
                        existingMarket.Contract.MarketApproved = marketDto.Contract.MarketApproved;
                        existingMarket.Contract.MarketVisa = marketDto.Contract.MarketVisa;
                        existingMarket.Contract.ApprovalNotified = marketDto.Contract.ApprovalNotified;
                        existingMarket.Contract.PrestataireSigned = marketDto.Contract.PrestataireSigned;
                        existingMarket.Contract.FinalGuaranteeUrl = marketDto.Contract.FinalGuaranteeUrl;
                        existingMarket.Contract.ServiceOrderUrl = marketDto.Contract.ServiceOrderUrl;
                    }
                    _logger.LogInformation("Updated Market {MarketId} with Reference {Reference}", marketDto.Id, marketDto.Reference);
                }
            }
        }
    }
}
