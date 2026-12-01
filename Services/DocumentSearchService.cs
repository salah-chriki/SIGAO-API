using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;

namespace sigao.api.Services
{
    /// <summary>
    /// Service for document search and filtering operations
    /// </summary>
    public class DocumentSearchService : IDocumentSearchService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly ILogger<DocumentSearchService> _logger;

        public DocumentSearchService(
            IDocumentRepository documentRepository,
            ILogger<DocumentSearchService> logger)
        {
            _documentRepository = documentRepository ?? throw new ArgumentNullException(nameof(documentRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Search documents with filtering, pagination, and sorting
        /// </summary>
        /// <param name="request">Search request with filters and pagination</param>
        /// <param name="userId">ID of the user performing the search</param>
        /// <param name="withinProjectIds">The projects the caller may see; null = no restriction (Admin)</param>
        /// <returns>Search results with documents and pagination info</returns>
        public async Task<DocumentSearchResult> SearchDocumentsAsync(DocumentSearchRequest request, string userId, IReadOnlyCollection<string>? withinProjectIds)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("User ID cannot be null or empty", nameof(userId));
            }

            _logger.LogDebug("Searching documents for user {UserId} with filters: Search='{Search}', Category={Category}, ProjectId={ProjectId}, Limit={Limit}, Offset={Offset}",
                userId, request.Search, request.Category, request.ProjectId, request.Limit, request.Offset);

            try
            {
                // Perform the search using the repository
                var (documents, totalCount) = await _documentRepository.SearchDocumentsAsync(
                    searchTerm: request.Search,
                    category: request.Category,
                    projectId: request.ProjectId,
                    userId: request.UserId, // Allow searching by specific user if provided
                    offset: request.Offset,
                    limit: request.Limit,
                    sortBy: request.SortBy,
                    sortOrder: request.SortOrder,
                    withinProjectIds: withinProjectIds
                );

                // Convert documents to DTOs
                var documentDtos = DocumentMapper.ToDtos(documents);

                // Create pagination info
                var paginationInfo = new PaginationInfo
                {
                    Offset = request.Offset,
                    Limit = request.Limit,
                    TotalCount = totalCount
                };

                // Create applied filters info
                var appliedFilters = new DocumentSearchFilters
                {
                    Search = request.Search,
                    Category = request.Category,
                    ProjectId = request.ProjectId,
                    UserId = request.UserId,
                    DateFrom = request.DateFrom,
                    DateTo = request.DateTo,
                    SortBy = request.SortBy,
                    SortOrder = request.SortOrder
                };

                var result = new DocumentSearchResult
                {
                    Documents = documentDtos,
                    Pagination = paginationInfo,
                    Filters = appliedFilters
                };

                _logger.LogDebug("Document search completed for user {UserId}. Found {TotalCount} documents, returning {ReturnedCount} documents",
                    userId, totalCount, documentDtos.Count());

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while searching documents for user {UserId}", userId);
                throw new InvalidOperationException($"Failed to search documents for user '{userId}'", ex);
            }
        }

        /// <summary>
        /// Get all available document categories with descriptions
        /// </summary>
        /// <returns>List of document category information</returns>
        public async Task<IEnumerable<DocumentCategoryInfo>> GetDocumentCategoriesAsync()
        {
            _logger.LogDebug("Retrieving document categories");

            try
            {
                // Get all enum values and create category info
                var categories = Enum.GetValues<DocumentCategory>()
                    .Select((category, index) => new DocumentCategoryInfo
                    {
                        Value = category.ToString(),
                        Label = GetCategoryLabel(category),
                        Description = GetCategoryDescription(category),
                        Order = index
                    })
                    .OrderBy(c => c.Order)
                    .ToList();

                _logger.LogDebug("Retrieved {CategoryCount} document categories", categories.Count);

                return await Task.FromResult(categories);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving document categories");
                throw new InvalidOperationException("Failed to retrieve document categories", ex);
            }
        }

        /// <summary>
        /// Get human-readable label for a document category
        /// </summary>
        /// <param name="category">The document category</param>
        /// <returns>Human-readable label</returns>
        private static string GetCategoryLabel(DocumentCategory category)
        {
            return category switch
            {
                DocumentCategory.Cps => "CPS",
                DocumentCategory.Rc => "RC",
                DocumentCategory.NoteDePresentation => "Note de présentation",
                DocumentCategory.AvisDeLAppelDOffre => "Avis de l'appel d'offre",
                DocumentCategory.Marche => "Marché",
                DocumentCategory.Os => "OS",
                DocumentCategory.AccordDg => "Accord du DG",
                DocumentCategory.Autre => "Autre",
                _ => category.ToString()
            };
        }

        /// <summary>
        /// Get description for a document category
        /// </summary>
        /// <param name="category">The document category</param>
        /// <returns>Category description</returns>
        private static string GetCategoryDescription(DocumentCategory category)
        {
            return category switch
            {
                DocumentCategory.Cps => "Cahier des clauses techniques particulières du projet",
                DocumentCategory.Rc => "Règlement de consultation et procédures",
                DocumentCategory.NoteDePresentation => "Spécifications fonctionnelles et techniques détaillées",
                DocumentCategory.AvisDeLAppelDOffre => "Documents relatifs au dossier d'appel d'offres",
                DocumentCategory.Marche => "Documents contractuels et accords",
                DocumentCategory.Os => "Plans techniques et schémas du projet",
                DocumentCategory.AccordDg => "Accord du Directeur Général requis avant publication de l'appel d'offres",
                DocumentCategory.Autre => "Autres documents non classifiés",
                _ => $"Documents de catégorie {category}"
            };
        }
    }
}
