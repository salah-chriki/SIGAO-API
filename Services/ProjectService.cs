using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Serilog;
using sigao.api.Core.Interfaces;
using sigao.api.Core.Services;
using sigao.api.DTOs;
using sigao.api.Interfaces;
using sigao.api.Mappers;
using sigao.api.Models;
using sigao.api.Data;
using sigao.api.Utilities;

namespace sigao.api.Services
{
    public class ProjectService : IProjectService
    {
        private readonly IProjectRepository _repository;
        private readonly IProjectPropertiesService _propertiesService;
        private readonly IProjectHistoryService _historyService;
        private readonly IBidService _bidService;
        private readonly IDocumentService _documentService;
        private readonly IDocumentManagementService _documentManagementService;
        private readonly IFileStorageService _fileStorageService;
        private readonly AppDbContext _context;
        private readonly ILogger<ProjectService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ProjectService(
            IProjectRepository repository,
            IProjectPropertiesService propertiesService,
            IProjectHistoryService historyService,
            IBidService bidService,
            IDocumentService documentService,
            IDocumentManagementService documentManagementService,
            IFileStorageService fileStorageService,
            AppDbContext context,
            ILogger<ProjectService> logger,
            IHttpContextAccessor httpContextAccessor
        )
        {
            _repository = repository;
            _propertiesService = propertiesService;
            _historyService = historyService;
            _bidService = bidService;
            _documentService = documentService;
            _documentManagementService = documentManagementService;
            _fileStorageService = fileStorageService;
            _context = context;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<IEnumerable<ProjectDto>> GetAllAsync(string? userId = null)
        {
            try
            {
                IEnumerable<Project> projects;
                if (string.IsNullOrWhiteSpace(userId))
                    projects = await _repository.GetAllAsync();
                else
                    projects = await _repository.GetByUserAccessAsync(userId);

                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve all projects");
                throw;
            }
        }

        public async Task<IEnumerable<ProjectKpiDto>> GetProjectsForKpis(string? userId = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(userId))
                {
                    var projects = await _repository.GetProjectsForKpis();
                    return projects;
                }

                var projectsForUser = await _repository.GetByUserAccessAsync(userId);
                return projectsForUser.Select(p => new ProjectKpiDto
                {
                    Id = p.Id,
                    DirectionId = p.ProjectMaster != null && p.ProjectMaster.Division != null ? p.ProjectMaster.Division.DirectionId : null,
                    Stage = p.Stage,
                    EstimatedBudget = p.Dao.EstimatedBudget,
                    RevisionsCount = p.Dao.Revisions.Count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve projects for KPIs");
                throw;
            }
        }

        public async Task<ProjectDto?> GetByIdAsync(string id)
        {
            try
            {
                var project = await _repository.GetByIdAsync(id);
                if (project == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found", id);
                    return null;
                }
                return ProjectMapper.ToDto(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get project {ProjectId}", id);
                throw;
            }
        }

        public async Task<ProjectDto> CreateAsync(Project project)
        {
            try
            {
                // Business logic validation
                if (string.IsNullOrWhiteSpace(project.Name))
                {
                    _logger.LogWarning("Attempt to create project with empty name");
                    throw new ArgumentException("Project name is required");
                }

                if (string.IsNullOrWhiteSpace(project.ProjectMasterId))
                {
                    _logger.LogWarning("Attempt to create project with empty ProjectMasterId");
                    throw new ArgumentException("Project Master ID is required");
                }
                if (string.IsNullOrWhiteSpace(project.InitiatorId))
                {
                    _logger.LogWarning("Attempt to create project with empty InitiatorId");
                    throw new ArgumentException("Initiator ID is required");
                }

                var created = await _repository.AddAsync(project);
                return ProjectMapper.ToDto(created);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create project {ProjectName}", project.Name);
                throw;
            }
        }

        public async Task UpdateAsync(string id, ProjectDto projectDto)
        {
            try
            {
                var existing = await _repository.GetWithDetailsAsync(id);
                if (existing == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found for update", id);
                    throw new KeyNotFoundException($"Project with id {id} not found");
                }

                _propertiesService.UpdateProjectProperties(existing, projectDto);
                _bidService.UpdateBids(existing, projectDto);
                await _historyService.UpdateProjectHistory(projectDto);
                await _repository.UpdateAsync(existing);
            }
            catch (Exception ex) when (ex is not KeyNotFoundException)
            {
                _logger.LogError(ex, "Failed to update project {ProjectId}", id);
                throw;
            }
        }

        public async Task DeleteAsync(string id)
        {
            try
            {
                var exists = await _repository.ExistsAsync(id);
                if (!exists)
                {
                    _logger.LogWarning("Project {ProjectId} not found for deletion", id);
                    throw new KeyNotFoundException($"Project with id {id} not found");
                }

                await _repository.DeleteAsync(id);
            }
            catch (Exception ex) when (ex is not KeyNotFoundException)
            {
                _logger.LogError(ex, "Failed to delete project {ProjectId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<ProjectDto>> GetByProjectMasterAsync(string projectMasterId)
        {
            try
            {
                var projects = await _repository.GetByProjectMasterAsync(projectMasterId);
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get projects for ProjectMaster {ProjectMasterId}",
                    projectMasterId
                );
                throw;
            }
        }

        public async Task<IEnumerable<ProjectDto>> GetByInitiatorAsync(string initiatorId)
        {
            try
            {
                var projects = await _repository.GetByInitiatorAsync(initiatorId);
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get projects for Initiator {InitiatorId}",
                    initiatorId
                );
                throw;
            }
        }

        public async Task<IEnumerable<ProjectDto>> GetByStageAsync(string stage)
        {
            try
            {
                var projects = await _repository.GetByStageAsync(stage);
                return ProjectMapper.ToDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get projects for Stage {Stage}", stage);
                throw;
            }
        }

        public async Task<ProjectDto?> GetWithDetailsAsync(string id)
        {
            try
            {
                var project = await _repository.GetWithDetailsAsync(id);
                if (project == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found with details", id);
                    return null;
                }
                return ProjectMapper.ToDto(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get project details for {ProjectId}", id);
                throw;
            }
        }

        public async Task<IEnumerable<ProjectSummaryDto>> GetProjectsSummaryAsync()
        {
            try
            {
                var projects = await _repository.GetAllAsync();
                return ProjectMapper.ToProjectSummaryDtos(projects);
                // var summaryDtos = new List<ProjectSummaryDto>();

                // foreach (var project in projects)
                // {
                //     var summaryDto = ProjectMapper.ToProjectSummaryDto(project);

                //     // Get the actual documents count using the new DocumentService method
                //     try
                //     {
                //         var daoDocuments = await _documentService.GetDaoDocumentsAsync(project.Id);
                //         summaryDto.Dao.DocumentsCount = daoDocuments.Count();
                //     }
                //     catch (Exception ex)
                //     {
                //         _logger.LogWarning(ex, "Failed to get documents count for project {ProjectId}, using default value", project.Id);
                //         summaryDto.Dao.DocumentsCount = 0;
                //     }

                //     summaryDtos.Add(summaryDto);
                // }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve projects summary");
                throw;
            }
        }

        public async Task<IEnumerable<ProjectSummaryDto>> GetProjectsSummaryForUserAsync(string userId)
        {
            try
            {
                var projects = await _repository.GetByUserAccessAsync(userId);
                return ProjectMapper.ToProjectSummaryDtos(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve projects summary for user {UserId}", userId);
                throw;
            }
        }

        public async Task<IEnumerable<DirectionDaoSummaryDto>> GetDirectionDaoSummaryAsync(
            string directionId
        )
        {
            try
            {
                var projects = await _repository.GetByDirectionAsync(directionId);
                var summaryDtos = new List<DirectionDaoSummaryDto>();

                foreach (var project in projects)
                {
                    var summaryDto = ProjectMapper.ToDirectionDaoSummaryDto(project);

                    // Get the actual documents count using the new DocumentService method
                    try
                    {
                        var daoDocuments = await _documentService.GetDaoDocumentsAsync(project.Id);
                        summaryDto.Dao.DocumentsCount = daoDocuments.Count();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to get documents count for project {ProjectId}, using default value", project.Id);
                        summaryDto.Dao.DocumentsCount = 0;
                    }

                    summaryDtos.Add(summaryDto);
                }

                return summaryDtos;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve direction DAO summary for direction {DirectionId}",
                    directionId
                );
                throw;
            }
        }

        public async Task<DaoDetailSummaryDto?> GetDaoDetailSummaryAsync(string id)
        {
            try
            {
                var project = await _repository.GetWithDetailsAsync(id);
                if (project == null)
                {
                    _logger.LogWarning("Project {ProjectId} not found for DAO detail summary", id);
                    return null;
                }
                return ProjectMapper.ToDaoDetailSummaryDto(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get DAO detail summary for project {ProjectId}",
                    id
                );
                throw;
            }
        }

        public async Task<ProcessOverviewSummaryDto> GetProcessOverviewSummaryAsync(
            string directionId,
            string divisionId
        )
        {
            try
            {
                var projects = await _repository.GetByDirectionAndDivisionAsync(
                    directionId,
                    divisionId
                );

                var stageCounts = projects
                    .GroupBy(p => p.Stage)
                    .ToDictionary(g => g.Key, g => g.Count());

                var totalBudget = projects.Sum(p => p.Dao.EstimatedBudget);

                // Calculate average processing time (simplified - you may need more complex logic)
                var completedProjects = projects.Where(p => p.Stage == "Completed").ToList();
                var averageProcessingTime = completedProjects.Any()
                    ? completedProjects.Average(p => (p.UpdatedAt - p.CreatedAt).TotalDays)
                    : 0;

                // Calculate delayed projects (simplified - projects older than 30 days in non-final stages)
                var delayedProjects = projects.Count(p =>
                    p.Stage != "Completed" && (DateTime.UtcNow - p.CreatedAt).TotalDays > 30
                );

                return new ProcessOverviewSummaryDto
                {
                    DirectionId = directionId,
                    DivisionId = divisionId,
                    StageCounts = stageCounts,
                    TotalProjects = projects.Count(),
                    TotalBudget = totalBudget,
                    AverageProcessingTime = averageProcessingTime,
                    DelayedProjects = delayedProjects,
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to get process overview summary for direction {DirectionId} and division {DivisionId}",
                    directionId,
                    divisionId
                );
                throw;
            }
        }
        public async Task<IEnumerable<ProjectHistoryDto>> GetRecentHistory(int limit = 5, string? userId = null)
        {
            // If no userId, just return global recent history
            if (string.IsNullOrWhiteSpace(userId))
            {
                var history = await _historyService.GetRecentHistory(limit);
                return ProjectHistoryMapper.ToDtos(history);
            }

            // Get recent history entries and filter by user's project access
            var historyAll = await _historyService.GetRecentHistory(limit * 5); // fetch more, then filter

            var accessibleProjects = (await _repository.GetByUserAccessAsync(userId)).Select(p => p.Id).ToHashSet();

            var filtered = historyAll.Where(h => h.ProjectId != null && accessibleProjects.Contains(h.ProjectId)).OrderByDescending(h => h.CreatedAt).Take(limit);

            return ProjectHistoryMapper.ToDtos(filtered);
        }

        public async Task FixDirectionAndDivisionIdAsync()
        {
            try
            {
                var projects = await _repository.GetAllAsync();
                foreach (var project in projects)
                {
                    if (string.IsNullOrWhiteSpace(project.DirectionId))
                    {
                        project.DirectionId = project.Initiator?.Division?.DirectionId;
                    }
                    if (string.IsNullOrWhiteSpace(project.DivisionId))
                    {
                        project.DivisionId = project.Initiator?.DivisionId;
                    }
                    await _repository.UpdateAsync(project);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to fix Direction and Division IDs for projects");
                throw;
            }
        }

        public async Task<ProjectDto> CreateWithDocumentsAsync(Project project, IEnumerable<CreateDocumentRequest> documentRequests)
        {
            var transactionId = Guid.NewGuid().ToString("N")[..8];
            var storedFilePaths = new List<string>();

            _logger.LogInformation("Starting project creation with documents. Transaction ID: {TransactionId}, Project: {ProjectName}, Documents: {DocumentCount}",
                transactionId, project.Name, documentRequests.Count());

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Comprehensive business logic validation
                ValidateProjectForCreation(project);

                // Create the project first
                var createdProject = await _repository.AddAsync(project);
                _logger.LogInformation("Created project {ProjectId} with DAO {DaoId} in transaction {TransactionId}",
                    createdProject.Id, createdProject.Dao, transactionId);

                // Process documents if any
                if (documentRequests.Any())
                {
                    var processedDocuments = await ProcessDocumentsForProject(createdProject, documentRequests, storedFilePaths, transactionId);
                    _logger.LogInformation("Processed {DocumentCount} documents for project {ProjectId} in transaction {TransactionId}",
                        processedDocuments.Count(), createdProject.Id, transactionId);
                }

                // Commit the transaction
                await transaction.CommitAsync();
                _logger.LogInformation("Successfully committed transaction {TransactionId} for project {ProjectId}", transactionId, createdProject.Id);

                // Return the project with documents included
                var projectWithDetails = await _repository.GetWithDetailsAsync(createdProject.Id);
                if (projectWithDetails == null)
                {
                    _logger.LogError("Failed to retrieve created project {ProjectId} after successful creation", createdProject.Id);
                    throw new InvalidOperationException($"Failed to retrieve created project {createdProject.Id}");
                }

                return ProjectMapper.ToDto(projectWithDetails);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transaction {TransactionId} failed for project {ProjectName}, initiating rollback", transactionId, project.Name);

                try
                {
                    // Rollback database transaction
                    await transaction.RollbackAsync();
                    _logger.LogInformation("Database transaction {TransactionId} rolled back successfully", transactionId);

                    // Clean up any stored files
                    if (storedFilePaths.Count > 0)
                    {
                        await CleanupStoredFilesAsync(storedFilePaths, transactionId);
                    }
                }
                catch (Exception rollbackEx)
                {
                    _logger.LogError(rollbackEx, "Error during rollback of transaction {TransactionId}", transactionId);
                }

                // Re-throw with enhanced error information
                throw new InvalidOperationException($"Failed to create project with documents. Transaction {transactionId} was rolled back.", ex);
            }
        }

        /// <summary>
        /// Validates project data for creation with comprehensive error messages
        /// </summary>
        private void ValidateProjectForCreation(Project project)
        {
            var validationErrors = new List<string>();

            if (string.IsNullOrWhiteSpace(project.Name))
            {
                validationErrors.Add("Project name is required and cannot be empty");
            }
            else if (project.Name.Length > 200) // Assuming max length
            {
                validationErrors.Add("Project name cannot exceed 200 characters");
            }

            if (string.IsNullOrWhiteSpace(project.ProjectMasterId))
            {
                validationErrors.Add("Project Master ID is required");
            }

            if (string.IsNullOrWhiteSpace(project.InitiatorId))
            {
                validationErrors.Add("Initiator ID is required");
            }

            if (project.Dao == null)
            {
                validationErrors.Add("Project must have a DAO (Dossier d'Appel d'Offres)");
            }
            else
            {
                if (project.Dao.EstimatedBudget <= 0)
                {
                    validationErrors.Add("DAO estimated budget must be greater than zero");
                }

                if (string.IsNullOrWhiteSpace(project.Dao.Description))
                {
                    validationErrors.Add("DAO description is required");
                }
            }

            if (validationErrors.Count > 0)
            {
                var errorMessage = $"Project validation failed: {string.Join("; ", validationErrors)}";
                _logger.LogWarning("Project validation failed for {ProjectName}: {ValidationErrors}", project.Name, string.Join(", ", validationErrors));
                throw new ArgumentException(errorMessage);
            }
        }

        /// <summary>
        /// Processes documents for a project with comprehensive error handling
        /// </summary>
        private async Task<IEnumerable<Document>> ProcessDocumentsForProject(
            Project project,
            IEnumerable<CreateDocumentRequest> documentRequests,
            List<string> storedFilePaths,
            string transactionId)
        {
            var processedDocuments = new List<Document>();
            var currentUser = _httpContextAccessor?.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "system";

            foreach (var (request, index) in documentRequests.Select((req, idx) => (req, idx)))
            {
                try
                {
                    _logger.LogDebug("Processing document {DocumentIndex}: {DocumentName} for project {ProjectId}",
                        index, request.Name, project.Id);

                    // Validate document request
                    ValidateDocumentRequest(request, index);

                    // Update document request to reference the created project's DAO and set UploadedBy
                    var updatedRequest = new CreateDocumentRequest
                    {
                        Name = request.Name,
                        Url = request.Url,
                        Size = request.Size,
                        Category = request.Category,
                        Type = request.Type,
                        DaoId = project.Id, // Use project ID as the DAO reference
                        UploadedBy = currentUser // Set the user who uploaded the document
                    };

                    // Track file path for potential cleanup
                    if (!string.IsNullOrEmpty(request.Url))
                    {
                        storedFilePaths.Add(request.Url);
                    }

                    var document = await _documentService.CreateDocumentAsync(updatedRequest);
                    processedDocuments.Add(document);

                    _logger.LogDebug("Successfully processed document {DocumentIndex}: {DocumentId} for project {ProjectId}",
                        index, document.Id, project.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process document {DocumentIndex}: {DocumentName} for project {ProjectId} in transaction {TransactionId}",
                        index, request.Name, project.Id, transactionId);
                    throw new InvalidOperationException($"Failed to process document '{request.Name}' (index {index}): {ex.Message}", ex);
                }
            }

            return processedDocuments;
        }

        /// <summary>
        /// Validates a document request with detailed error reporting
        /// </summary>
        private void ValidateDocumentRequest(CreateDocumentRequest request, int index)
        {
            var validationErrors = new List<string>();

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                validationErrors.Add("Document name is required");
            }
            else if (request.Name.Length > 255) // Assuming max length
            {
                validationErrors.Add("Document name cannot exceed 255 characters");
            }

            if (request.Size <= 0)
            {
                validationErrors.Add("Document size must be greater than zero");
            }

            if (string.IsNullOrWhiteSpace(request.Type))
            {
                validationErrors.Add("Document type (MIME type) is required");
            }

            if (!Enum.IsDefined(typeof(DocumentCategory), request.Category))
            {
                validationErrors.Add($"Invalid document category: {request.Category}");
            }

            if (validationErrors.Count > 0)
            {
                var errorMessage = $"Document validation failed at index {index}: {string.Join("; ", validationErrors)}";
                throw new ArgumentException(errorMessage);
            }
        }

        /// <summary>
        /// Creates a project with file uploads, handling actual file storage
        /// </summary>
        public async Task<ProjectDto> CreateWithDocumentsAsync(Project project, IFormFileCollection files, string[]? documentCategories = null)
        {
            var transactionId = Guid.NewGuid().ToString("N")[..8];
            var storedFilePaths = new List<string>();

            _logger.LogInformation("Starting project creation with file uploads. Transaction ID: {TransactionId}, Project: {ProjectName}, Files: {FileCount}",
                transactionId, project.Name, files?.Count ?? 0);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Comprehensive business logic validation
                ValidateProjectForCreation(project);

                // Create the project first
                var createdProject = await _repository.AddAsync(project);
                _logger.LogInformation("Created project {ProjectId} with DAO {DaoId} in transaction {TransactionId}",
                    createdProject.Id, createdProject.Dao, transactionId);

                // Process file uploads if any
                if (files != null && files.Count > 0)
                {
                    var documentRequests = await ProcessFileUploadsAsync(files, documentCategories, createdProject.Id, storedFilePaths, transactionId);
                    var processedDocuments = await ProcessDocumentsForProject(createdProject, documentRequests, storedFilePaths, transactionId);
                    _logger.LogInformation("Processed {DocumentCount} file uploads for project {ProjectId} in transaction {TransactionId}",
                        processedDocuments.Count(), createdProject.Id, transactionId);
                }

                // Commit the transaction
                await transaction.CommitAsync();
                _logger.LogInformation("Successfully committed transaction {TransactionId} for project {ProjectId}", transactionId, createdProject.Id);

                // Return the project with documents included
                var projectWithDetails = await _repository.GetWithDetailsAsync(createdProject.Id);
                if (projectWithDetails == null)
                {
                    _logger.LogError("Failed to retrieve created project {ProjectId} after successful creation", createdProject.Id);
                    throw new InvalidOperationException($"Failed to retrieve created project {createdProject.Id}");
                }

                return ProjectMapper.ToDto(projectWithDetails);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transaction {TransactionId} failed for project {ProjectName}, initiating rollback", transactionId, project.Name);

                try
                {
                    // Rollback database transaction
                    await transaction.RollbackAsync();
                    _logger.LogInformation("Database transaction {TransactionId} rolled back successfully", transactionId);

                    // Clean up any stored files
                    if (storedFilePaths.Count > 0)
                    {
                        await CleanupStoredFilesAsync(storedFilePaths, transactionId);
                    }
                }
                catch (Exception rollbackEx)
                {
                    _logger.LogError(rollbackEx, "Error during rollback of transaction {TransactionId}", transactionId);
                }

                // Re-throw with enhanced error information
                throw new InvalidOperationException($"Failed to create project with file uploads. Transaction {transactionId} was rolled back.", ex);
            }
        }

        /// <summary>
        /// Processes file uploads and returns document requests with stored file information
        /// </summary>
        private async Task<List<CreateDocumentRequest>> ProcessFileUploadsAsync(
            IFormFileCollection files,
            string[]? documentCategories,
            string projectId,
            List<string> storedFilePaths,
            string transactionId)
        {
            var documentRequests = new List<CreateDocumentRequest>();

            for (int i = 0; i < files.Count; i++)
            {
                var file = files[i];

                try
                {
                    _logger.LogDebug("Processing file upload {FileIndex}: {FileName} for project {ProjectId}",
                        i, file.FileName, projectId);

                    // Validate file before storage
                    if (file == null || file.Length == 0)
                    {
                        throw new ArgumentException($"File at index {i} is empty or null");
                    }

                    // Store the file using FileStorageService
                    var storageResult = await _fileStorageService.StoreFileAsync(file, $"projects/{projectId}");

                    if (!storageResult.Success)
                    {
                        throw new InvalidOperationException($"Failed to store file '{file.FileName}': {storageResult.ErrorMessage}");
                    }

                    // Track stored file path for potential cleanup
                    storedFilePaths.Add(storageResult.FilePath!);

                    // Generate accessible URL for the stored file
                    var fileUrl = GenerateFileUrl(storageResult.FilePath!, storageResult.FileName!);

                    // Get category from parallel array or default to "Autre"
                    var categoryString = documentCategories != null && i < documentCategories.Length
                        ? documentCategories[i]
                        : "Autre";

                    if (!DocumentCategoryValidator.TryParseCategory(categoryString, out var category))
                    {
                        _logger.LogWarning("Invalid document category: {Category} at index {Index}, defaulting to Autre", categoryString, i);
                        category = DocumentCategory.Autre;
                    }

                    // Create document request with stored file information
                    var documentRequest = new CreateDocumentRequest
                    {
                        Name = file.FileName,
                        Url = fileUrl,
                        Size = file.Length,
                        Category = category,
                        Type = file.ContentType,
                        DaoId = projectId // Use project ID as the DAO reference
                        // Note: UploadedBy will be set in ProcessDocumentsForProject method
                    };

                    documentRequests.Add(documentRequest);

                    _logger.LogDebug("Successfully processed file upload {FileIndex}: {FileName} -> {FilePath} for project {ProjectId}",
                        i, file.FileName, storageResult.FilePath, projectId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process file upload {FileIndex}: {FileName} for project {ProjectId} in transaction {TransactionId}",
                        i, file.FileName, projectId, transactionId);
                    throw new InvalidOperationException($"Failed to process file '{file.FileName}' (index {i}): {ex.Message}", ex);
                }
            }

            return documentRequests;
        }

        /// <summary>
        /// Generates a publicly accessible URL for a stored file
        /// </summary>
        private string GenerateFileUrl(string filePath, string fileName)
        {
            try
            {
                // Normalize the file path to use forward slashes
                var normalizedFilePath = filePath.Replace('\\', '/');

                // Get the current directory and normalize it
                var currentDirectory = Directory.GetCurrentDirectory().Replace('\\', '/');

                // Remove the current directory prefix if present to get relative path
                string relativePath;
                if (normalizedFilePath.StartsWith(currentDirectory, StringComparison.OrdinalIgnoreCase))
                {
                    relativePath = normalizedFilePath.Substring(currentDirectory.Length).TrimStart('/');
                }
                else
                {
                    // If the path doesn't start with current directory, assume it's already relative
                    relativePath = normalizedFilePath.TrimStart('/');
                }

                // The static file serving is configured to serve files from "uploads/documents" at "/uploads/documents"
                // If the relative path already contains the full path including "uploads/documents", use it directly
                // Otherwise, we need to construct the proper path for the static file endpoint
                string fileUrl;
                if (relativePath.StartsWith("uploads/documents/", StringComparison.OrdinalIgnoreCase))
                {
                    // Path already includes uploads/documents, use the relative path after removing it
                    var pathAfterUploads = relativePath.Substring("uploads/documents/".Length);
                    fileUrl = $"/uploads/documents/{pathAfterUploads}";
                }
                else
                {
                    // Path doesn't include uploads/documents, assume it's just the file path within the uploads directory
                    fileUrl = $"/uploads/documents/{relativePath}";
                }

                _logger.LogDebug("Generated file URL: {FilePath} -> {FileUrl}", filePath, fileUrl);
                return fileUrl;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating file URL for path: {FilePath}", filePath);
                // Fallback to a basic URL structure using just the filename
                return $"/uploads/documents/{fileName}";
            }
        }

        /// <summary>
        /// Updates documents associated with a project
        /// This method handles document-related updates during project updates,
        /// including metadata synchronization and conditional updates
        /// </summary>
        /// <param name="projectId">The project ID</param>
        /// <param name="projectDto">The project DTO containing potential document updates</param>
        private async Task UpdateDocumentsAsync(string projectId, ProjectDto projectDto)
        {
            try
            {
                _logger.LogInformation("Updating documents for project {ProjectId}", projectId);

                // Get current documents associated with the project
                var daoDocuments = await _documentService.GetDaoDocumentsAsync(projectId);
                var projectDocuments = await _documentService.GetProjectDocumentsAsync(projectId);

                var allDocuments = daoDocuments.Concat(projectDocuments).ToList();
                var totalDocuments = allDocuments.Count;

                _logger.LogInformation("Found {TotalDocuments} documents for project {ProjectId} (DAO: {DaoCount}, Project: {ProjectCount})",
                    totalDocuments, projectId, daoDocuments.Count(), projectDocuments.Count());

                if (totalDocuments == 0)
                {
                    _logger.LogInformation("No documents found for project {ProjectId}, skipping document updates", projectId);
                    return;
                }

                // Example document update operations based on project changes
                var documentsUpdated = 0;

                // 1. Update document categories based on project stage changes
                if (await ShouldUpdateDocumentCategoriesForStage(projectDto.Stage))
                {
                    documentsUpdated += await UpdateDocumentCategoriesForStage(allDocuments, projectDto.Stage, projectId);
                }

                // 2. Sync document metadata with project information
                documentsUpdated += await SynchronizeDocumentMetadata(allDocuments, projectDto, projectId);

                // 3. Update document paths if needed (following memory specifications)
                documentsUpdated += await UpdateDocumentPaths(allDocuments, projectId);

                // 4. Log summary of document updates
                if (documentsUpdated > 0)
                {
                    _logger.LogInformation("Successfully updated {UpdatedCount} documents for project {ProjectId}",
                        documentsUpdated, projectId);
                }
                else
                {
                    _logger.LogInformation("No document updates required for project {ProjectId}", projectId);
                }

                _logger.LogInformation("Successfully processed document updates for project {ProjectId}", projectId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update documents for project {ProjectId}", projectId);
                // Don't throw here to avoid breaking the entire project update
                // Document updates are considered non-critical for project property updates
            }
        }

        /// <summary>
        /// Determines if document categories should be updated based on project stage
        /// </summary>
        private Task<bool> ShouldUpdateDocumentCategoriesForStage(string stage)
        {
            // Business logic to determine if stage changes require document category updates
            var stagesRequiringDocumentUpdates = new[] { "DAO", "Evaluation", "Contract", "Execution" };
            return Task.FromResult(stagesRequiringDocumentUpdates.Contains(stage, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Updates document categories based on project stage
        /// </summary>
        private async Task<int> UpdateDocumentCategoriesForStage(List<Document> documents, string stage, string projectId)
        {
            var updatedCount = 0;

            try
            {
                _logger.LogDebug("Updating document categories for project {ProjectId} stage {Stage}", projectId, stage);

                foreach (var document in documents)
                {
                    // Example: Update document category based on stage
                    DocumentCategory? newCategory = stage.ToLowerInvariant() switch
                    {
                        "dao" when document.Category == DocumentCategory.Autre => DocumentCategory.DossierAppelOffres,
                        "evaluation" when document.Category == DocumentCategory.Autre => DocumentCategory.SpecificationsFonctionnelles,
                        "contract" when document.Category == DocumentCategory.Autre => DocumentCategory.Contrat,
                        _ => null
                    };

                    if (newCategory.HasValue && newCategory.Value != document.Category)
                    {
                        var updateRequest = new UpdateDocumentRequest
                        {
                            Category = newCategory.Value
                        };

                        // For now, we'll use a system user ID - in a real scenario, this should be the actual user
                        var systemUserId = "system";

                        try
                        {
                            await _documentManagementService.UpdateDocumentMetadataAsync(document.Id, updateRequest, systemUserId);
                            updatedCount++;
                            _logger.LogDebug("Updated document {DocumentId} category to {NewCategory}", document.Id, newCategory.Value);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to update category for document {DocumentId}", document.Id);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating document categories for project {ProjectId}", projectId);
            }

            return updatedCount;
        }

        /// <summary>
        /// Synchronizes document metadata with project information
        /// </summary>
        private async Task<int> SynchronizeDocumentMetadata(List<Document> documents, ProjectDto projectDto, string projectId)
        {
            var updatedCount = 0;

            try
            {
                _logger.LogDebug("Synchronizing document metadata for project {ProjectId}", projectId);

                foreach (var document in documents)
                {
                    // Example: Update document descriptions to include project name
                    var expectedDescription = $"Document for project: {projectDto.Name}";

                    if (string.IsNullOrEmpty(document.Description) ||
                        !document.Description.Contains(projectDto.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        var updateRequest = new UpdateDocumentRequest
                        {
                            Description = expectedDescription
                        };

                        var systemUserId = "system";

                        try
                        {
                            await _documentManagementService.UpdateDocumentMetadataAsync(document.Id, updateRequest, systemUserId);
                            updatedCount++;
                            _logger.LogDebug("Updated document {DocumentId} description", document.Id);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to update description for document {DocumentId}", document.Id);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error synchronizing document metadata for project {ProjectId}", projectId);
            }

            return updatedCount;
        }

        /// <summary>
        /// Updates document paths to ensure consistency with standardized '/uploads/documents' path
        /// Following memory specification for document path standardization
        /// </summary>
        private async Task<int> UpdateDocumentPaths(List<Document> documents, string projectId)
        {
            var updatedCount = 0;

            try
            {
                _logger.LogDebug("Checking document paths for project {ProjectId}", projectId);

                foreach (var document in documents)
                {
                    // Check if document URL needs to be updated to follow standardized path
                    if (!string.IsNullOrEmpty(document.Url) && !document.Url.Contains("/uploads/documents/"))
                    {
                        // Extract filename and reconstruct URL with standardized path
                        var fileName = Path.GetFileName(document.Url);
                        var standardizedUrl = $"/uploads/documents/{fileName}";

                        if (document.Url != standardizedUrl)
                        {
                            try
                            {
                                // Update the document URL directly through DocumentService
                                var updatedDocument = await _documentService.UpdateDocumentAsync(
                                    document.Id,
                                    document.Name,
                                    standardizedUrl,
                                    document.Size,
                                    document.Category,
                                    document.Type
                                );

                                updatedCount++;
                                _logger.LogDebug("Updated document {DocumentId} URL from {OldUrl} to {NewUrl}",
                                    document.Id, document.Url, standardizedUrl);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Failed to update URL for document {DocumentId}", document.Id);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating document paths for project {ProjectId}", projectId);
            }

            return updatedCount;
        }

        /// <summary>
        /// Cleans up stored files during rollback using FileStorageService
        /// </summary>
        private async Task CleanupStoredFilesAsync(List<string> filePaths, string transactionId)
        {
            _logger.LogInformation("Cleaning up {FileCount} stored files for transaction {TransactionId}", filePaths.Count, transactionId);

            var cleanupTasks = filePaths.Select(async filePath =>
            {
                try
                {
                    var deleted = await _fileStorageService.DeleteFileAsync(filePath);
                    if (deleted)
                    {
                        _logger.LogInformation("Successfully deleted file during rollback: {FilePath}", filePath);
                    }
                    else
                    {
                        _logger.LogWarning("File not found for deletion during rollback: {FilePath}", filePath);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to delete file during rollback: {FilePath}", filePath);
                }
            });

            await Task.WhenAll(cleanupTasks);
        }
    }
}
