using Serilog;
using sigao.api.Core.Interfaces;
using sigao.api.DTOs;
using sigao.api.Models;

namespace sigao.api.Core.BusinessLogic
{
    public class BidManager : IBidManager
    {
        public BidManager() {}

        public void UpdateProjectBids(Project project, ProjectDto projectDto)
        {
            Log.Information("Starting bid update for project {ProjectId}", project.Id);

            InitializeBidsCollection(project);
            var (existingBidIds, incomingBidIds) = GetBidIdSets(project, projectDto);

            if (projectDto.Bids != null)
            {
                HandleIncomingBids(project, projectDto.Bids, existingBidIds);
            }

            RemoveDeletedBids(project, incomingBidIds);

            Log.Information("Completed bid update for project {ProjectId}", project.Id);
        }

        public void UpdateBidProperties(Bid existingBid, Bid updatedBid)
        {
            Log.Information("Updating properties for bid {BidId}", existingBid.Id);

            existingBid.CompanyName = updatedBid.CompanyName;
            existingBid.TaxId = updatedBid.TaxId;
            existingBid.Amount = updatedBid.Amount;
            existingBid.ExecutionTimeframe = updatedBid.ExecutionTimeframe;
            existingBid.SubmissionDate = updatedBid.SubmissionDate;
            existingBid.Observations = updatedBid.Observations;

            Log.Information("Completed updating properties for bid {BidId}", existingBid.Id);
        }

        private void InitializeBidsCollection(Project project)
        {
            if (project.Bids == null)
            {
                project.Bids = new List<Bid>();
                Log.Debug("Initialized new bids collection for project {ProjectId}", project.Id);
            }
        }

        private (HashSet<int> ExistingBids, HashSet<int> IncomingBids) GetBidIdSets(Project project, ProjectDto projectDto)
        {
            var existingBidIds = project.Bids.Select(b => b.Id).ToHashSet();
            var incomingBidIds = projectDto.Bids?.Select(b => b.Id).ToHashSet() ?? new HashSet<int>();
            return (existingBidIds, incomingBidIds);
        }

        private void HandleIncomingBids(Project project, IEnumerable<Bid> incomingBids, HashSet<int> existingBidIds)
        {
            foreach (var bidDto in incomingBids)
            {
                if (bidDto.Id == 0 || !existingBidIds.Contains(bidDto.Id))
                {
                    AddNewBid(project, bidDto);
                }
                else
                {
                    UpdateExistingBid(project, bidDto);
                }
            }
        }

        private void AddNewBid(Project project, Bid newBid)
        {
            Log.Information("Adding new bid for project {ProjectId}", project.Id);
            project.Bids.Add(newBid);
        }

        private void UpdateExistingBid(Project project, Bid updatedBid)
        {
            var existingBid = project.Bids.FirstOrDefault(b => b.Id == updatedBid.Id);
            if (existingBid != null)
            {
                Log.Information("Updating existing bid {BidId} for project {ProjectId}", updatedBid.Id, project.Id);
                UpdateBidProperties(existingBid, updatedBid);
            }
        }

        private void RemoveDeletedBids(Project project, HashSet<int> incomingBidIds)
        {
            var bidsToRemove = project.Bids
                .Where(b => !incomingBidIds.Contains(b.Id))
                .ToList();

            foreach (var bid in bidsToRemove)
            {
                Log.Information("Removing bid {BidId} from project {ProjectId}", bid.Id, project.Id);
                project.Bids.Remove(bid);
            }
        }
    }
}
