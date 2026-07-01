using Microsoft.Extensions.Logging;
using sigao.api.Interfaces;
using sigao.api.Models;
using sigao.api.DTOs;

namespace sigao.api.Services
{
    /// <summary>
    /// Service for validating document operations against workflow context and user roles
    /// </summary>
    public class WorkflowPermissionService : IWorkflowPermissionService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IUserRepository _userRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly IPermissionService _permissionService;
        private readonly ILogger<WorkflowPermissionService> _logger;

        // Workflow step constants
        private static class WorkflowSteps
        {
            public const string Draft = "Draft";
            public const string Review = "Review";
            public const string Approval = "Approval";
            public const string Published = "Published";
            public const string Archived = "Archived";
        }

        // Role constants
        private static class Roles
        {
            public const string Admin = "Admin";
            public const string Manager = "Manager";
            public const string User = "User";
            public const string Reviewer = "Reviewer";
            public const string Approver = "Approver";
        }

        public WorkflowPermissionService(
            IDocumentRepository documentRepository,
            IUserRepository userRepository,
            IProjectRepository projectRepository,
            IPermissionService permissionService,
            ILogger<WorkflowPermissionService> logger)
        {
            _documentRepository = documentRepository;
            _userRepository = userRepository;
            _projectRepository = projectRepository;
            _permissionService = permissionService;
            _logger = logger;
        }

        /// <summary>
        /// Validates if a user can perform a document operation based on workflow context
        /// </summary>
        public async Task<WorkflowPermissionResult> ValidateDocumentOperationAsync(
            string documentId, 
            string userId, 
            DocumentOperation operation, 
            string? workflowStep = null)
        {
            try
            {
                _logger.LogDebug("Validating workflow permission for user {UserId}, document {DocumentId}, operation {Operation}, step {WorkflowStep}", 
                    userId, documentId, operation, workflowStep);

                // Basic validation
                if (string.IsNullOrWhiteSpace(documentId) || string.IsNullOrWhiteSpace(userId))
                {
                    return new WorkflowPermissionResult
                    {
                        IsAllowed = false,
                        Reason = "Invalid document ID or user ID",
                        ErrorCode = "INVALID_PARAMETERS"
                    };
                }

                // Get document and user information
                var document = await _documentRepository.GetByIdAsync(documentId);
                if (document == null)
                {
                    return new WorkflowPermissionResult
                    {
                        IsAllowed = false,
                        Reason = "Document not found",
                        ErrorCode = "DOCUMENT_NOT_FOUND"
                    };
                }

                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    return new WorkflowPermissionResult
                    {
                        IsAllowed = false,
                        Reason = "User not found",
                        ErrorCode = "USER_NOT_FOUND"
                    };
                }

                // Admin users can perform all operations
                if (user.Role == Roles.Admin)
                {
                    _logger.LogDebug("Admin user {UserId} granted permission for operation {Operation}", userId, operation);
                    return new WorkflowPermissionResult
                    {
                        IsAllowed = true,
                        Reason = "Admin user has full permissions"
                    };
                }

                // Get the current workflow step (from parameter or determine from document/project state)
                var currentStep = workflowStep ?? await DetermineWorkflowStepAsync(document);

                // Validate operation based on workflow step and user role
                var result = await ValidateOperationByWorkflowAsync(document, user, operation, currentStep);

                _logger.LogDebug("Workflow permission validation result for user {UserId}: {IsAllowed} - {Reason}", 
                    userId, result.IsAllowed, result.Reason);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating workflow permission for user {UserId}, document {DocumentId}, operation {Operation}", 
                    userId, documentId, operation);
                
                return new WorkflowPermissionResult
                {
                    IsAllowed = false,
                    Reason = "Error occurred during permission validation",
                    ErrorCode = "VALIDATION_ERROR"
                };
            }
        }

        /// <summary>
        /// Validates if a user can transition a document to a specific workflow step
        /// </summary>
        public async Task<WorkflowPermissionResult> ValidateWorkflowTransitionAsync(
            string documentId, 
            string userId, 
            string fromStep, 
            string toStep)
        {
            try
            {
                _logger.LogDebug("Validating workflow transition for user {UserId}, document {DocumentId}, from {FromStep} to {ToStep}", 
                    userId, documentId, fromStep, toStep);

                // Basic validation
                if (string.IsNullOrWhiteSpace(documentId) || string.IsNullOrWhiteSpace(userId) ||
                    string.IsNullOrWhiteSpace(fromStep) || string.IsNullOrWhiteSpace(toStep))
                {
                    return new WorkflowPermissionResult
                    {
                        IsAllowed = false,
                        Reason = "Invalid parameters for workflow transition",
                        ErrorCode = "INVALID_PARAMETERS"
                    };
                }

                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    return new WorkflowPermissionResult
                    {
                        IsAllowed = false,
                        Reason = "User not found",
                        ErrorCode = "USER_NOT_FOUND"
                    };
                }

                // Admin users can perform all transitions
                if (user.Role == Roles.Admin)
                {
                    return new WorkflowPermissionResult
                    {
                        IsAllowed = true,
                        Reason = "Admin user can perform any workflow transition"
                    };
                }

                // Validate the transition is allowed
                if (!IsValidWorkflowTransition(fromStep, toStep))
                {
                    return new WorkflowPermissionResult
                    {
                        IsAllowed = false,
                        Reason = $"Invalid workflow transition from {fromStep} to {toStep}",
                        ErrorCode = "INVALID_TRANSITION"
                    };
                }

                // Check if user has permission for this specific transition
                var canTransition = await CanUserPerformTransitionAsync(user, fromStep, toStep, documentId);
                
                return new WorkflowPermissionResult
                {
                    IsAllowed = canTransition.allowed,
                    Reason = canTransition.reason,
                    ErrorCode = canTransition.allowed ? null : "TRANSITION_NOT_ALLOWED"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating workflow transition for user {UserId}, document {DocumentId}", userId, documentId);
                
                return new WorkflowPermissionResult
                {
                    IsAllowed = false,
                    Reason = "Error occurred during transition validation",
                    ErrorCode = "VALIDATION_ERROR"
                };
            }
        }

        /// <summary>
        /// Gets all available workflow steps for a document based on current state and user role
        /// </summary>
        public async Task<IEnumerable<WorkflowStepInfo>> GetAvailableWorkflowStepsAsync(string documentId, string userId)
        {
            try
            {
                var steps = new List<WorkflowStepInfo>();

                var document = await _documentRepository.GetByIdAsync(documentId);
                var user = await _userRepository.GetByIdAsync(userId);

                if (document == null || user == null)
                {
                    return steps;
                }

                var currentStep = await DetermineWorkflowStepAsync(document);

                // Define available transitions based on current step and user role
                var availableTransitions = GetAvailableTransitions(currentStep, user.Role);

                foreach (var transition in availableTransitions)
                {
                    var stepInfo = new WorkflowStepInfo
                    {
                        StepName = transition,
                        DisplayName = GetWorkflowStepDisplayName(transition),
                        Description = GetWorkflowStepDescription(transition),
                        RequiredRole = GetRequiredRoleForStep(transition),
                        IsCurrentStep = transition == currentStep
                    };

                    steps.Add(stepInfo);
                }

                return steps;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting available workflow steps for document {DocumentId} and user {UserId}", documentId, userId);
                return Enumerable.Empty<WorkflowStepInfo>();
            }
        }

        /// <summary>
        /// Gets workflow validation rules for a specific role
        /// </summary>
        public async Task<IEnumerable<WorkflowValidationRule>> GetWorkflowRulesForRoleAsync(string role)
        {
            try
            {
                var rules = new List<WorkflowValidationRule>();

                switch (role)
                {
                    case Roles.Admin:
                        rules.AddRange(GetAdminWorkflowRules());
                        break;
                    case Roles.Manager:
                        rules.AddRange(GetManagerWorkflowRules());
                        break;
                    case Roles.Reviewer:
                        rules.AddRange(GetReviewerWorkflowRules());
                        break;
                    case Roles.Approver:
                        rules.AddRange(GetApproverWorkflowRules());
                        break;
                    case Roles.User:
                        rules.AddRange(GetUserWorkflowRules());
                        break;
                    default:
                        rules.AddRange(GetDefaultWorkflowRules());
                        break;
                }

                return await Task.FromResult(rules);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting workflow rules for role {Role}", role);
                return Enumerable.Empty<WorkflowValidationRule>();
            }
        }

        /// <summary>
        /// Determines the current workflow step for a document
        /// </summary>
        private async Task<string> DetermineWorkflowStepAsync(Document document)
        {
            try
            {
                // In a real implementation, this would check the document's workflow state
                // For now, we'll use a simple heuristic based on document properties
                
                // Check if document is in a project and get project status
                if (!string.IsNullOrEmpty(document.DocumentableId) && document.DocumentableType == "Project")
                {
                    var project = await _projectRepository.GetByIdAsync(document.DocumentableId);
                    if (project != null)
                    {
                        // Map project stage to workflow step (Stage is now on Dao)
                        return project.Dao.Stage switch
                        {
                            "ELABORATION" => WorkflowSteps.Draft,
                            "VALIDATION_SM" => WorkflowSteps.Review,
                            "VALIDATION_CE" => WorkflowSteps.Approval,
                            "VALIDATION_ESTIMATION_SB" => WorkflowSteps.Approval,
                            "READY_FOR_PUBLICATION" => WorkflowSteps.Approval,
                            "TENDERING" => WorkflowSteps.Published,
                            "AWARDING" => WorkflowSteps.Published,
                            "CLOSED" => WorkflowSteps.Archived,
                            _ => WorkflowSteps.Draft
                        };
                    }
                }

                // Default to Draft for new documents
                return WorkflowSteps.Draft;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error determining workflow step for document {DocumentId}", document.Id);
                return WorkflowSteps.Draft;
            }
        }

        /// <summary>
        /// Validates operation based on workflow step and user role
        /// </summary>
        private async Task<WorkflowPermissionResult> ValidateOperationByWorkflowAsync(
            Document document, 
            User user, 
            DocumentOperation operation, 
            string workflowStep)
        {
            // Check basic permissions first
            var hasBasicPermission = operation switch
            {
                DocumentOperation.Read => await _permissionService.CanReadDocumentAsync(document.Id, user.Id),
                DocumentOperation.Update => await _permissionService.CanModifyDocumentAsync(document.Id, user.Id),
                DocumentOperation.Delete => await _permissionService.CanDeleteDocumentAsync(document.Id, user.Id),
                _ => false
            };

            if (!hasBasicPermission)
            {
                return new WorkflowPermissionResult
                {
                    IsAllowed = false,
                    Reason = $"User does not have basic {operation} permission for this document",
                    ErrorCode = "INSUFFICIENT_BASIC_PERMISSIONS"
                };
            }

            // Apply workflow-specific rules
            return workflowStep switch
            {
                WorkflowSteps.Draft => ValidateDraftStepOperation(user, operation),
                WorkflowSteps.Review => ValidateReviewStepOperation(user, operation),
                WorkflowSteps.Approval => ValidateApprovalStepOperation(user, operation),
                WorkflowSteps.Published => ValidatePublishedStepOperation(user, operation),
                WorkflowSteps.Archived => ValidateArchivedStepOperation(user, operation),
                _ => new WorkflowPermissionResult
                {
                    IsAllowed = false,
                    Reason = $"Unknown workflow step: {workflowStep}",
                    ErrorCode = "UNKNOWN_WORKFLOW_STEP"
                }
            };
        }

        private WorkflowPermissionResult ValidateDraftStepOperation(User user, DocumentOperation operation)
        {
            // In draft step, document owners and managers can perform most operations
            var allowedRoles = new[] { Roles.Admin, Roles.Manager, Roles.User };
            
            if (!allowedRoles.Contains(user.Role))
            {
                return new WorkflowPermissionResult
                {
                    IsAllowed = false,
                    Reason = $"Role {user.Role} cannot perform {operation} operations on draft documents",
                    ErrorCode = "ROLE_NOT_ALLOWED_IN_DRAFT"
                };
            }

            return new WorkflowPermissionResult
            {
                IsAllowed = true,
                Reason = $"User with role {user.Role} can perform {operation} on draft documents"
            };
        }

        private WorkflowPermissionResult ValidateReviewStepOperation(User user, DocumentOperation operation)
        {
            // In review step, only reviewers, managers, and admins can modify
            if (operation == DocumentOperation.Update || operation == DocumentOperation.Delete)
            {
                var allowedRoles = new[] { Roles.Admin, Roles.Manager, Roles.Reviewer };
                
                if (!allowedRoles.Contains(user.Role))
                {
                    return new WorkflowPermissionResult
                    {
                        IsAllowed = false,
                        Reason = $"Role {user.Role} cannot modify documents in review step",
                        ErrorCode = "MODIFICATION_NOT_ALLOWED_IN_REVIEW"
                    };
                }
            }

            return new WorkflowPermissionResult
            {
                IsAllowed = true,
                Reason = $"User with role {user.Role} can perform {operation} on documents in review"
            };
        }

        private WorkflowPermissionResult ValidateApprovalStepOperation(User user, DocumentOperation operation)
        {
            // In approval step, only approvers, managers, and admins can modify
            if (operation == DocumentOperation.Update || operation == DocumentOperation.Delete)
            {
                var allowedRoles = new[] { Roles.Admin, Roles.Manager, Roles.Approver };
                
                if (!allowedRoles.Contains(user.Role))
                {
                    return new WorkflowPermissionResult
                    {
                        IsAllowed = false,
                        Reason = $"Role {user.Role} cannot modify documents in approval step",
                        ErrorCode = "MODIFICATION_NOT_ALLOWED_IN_APPROVAL"
                    };
                }
            }

            return new WorkflowPermissionResult
            {
                IsAllowed = true,
                Reason = $"User with role {user.Role} can perform {operation} on documents in approval"
            };
        }

        private WorkflowPermissionResult ValidatePublishedStepOperation(User user, DocumentOperation operation)
        {
            // Published documents have restricted modification
            if (operation == DocumentOperation.Update || operation == DocumentOperation.Delete)
            {
                var allowedRoles = new[] { Roles.Admin, Roles.Manager };
                
                if (!allowedRoles.Contains(user.Role))
                {
                    return new WorkflowPermissionResult
                    {
                        IsAllowed = false,
                        Reason = $"Role {user.Role} cannot modify published documents",
                        ErrorCode = "MODIFICATION_NOT_ALLOWED_PUBLISHED"
                    };
                }
            }

            return new WorkflowPermissionResult
            {
                IsAllowed = true,
                Reason = $"User with role {user.Role} can perform {operation} on published documents"
            };
        }

        private WorkflowPermissionResult ValidateArchivedStepOperation(User user, DocumentOperation operation)
        {
            // Archived documents are read-only except for admins
            if (operation == DocumentOperation.Update || operation == DocumentOperation.Delete)
            {
                if (user.Role != Roles.Admin)
                {
                    return new WorkflowPermissionResult
                    {
                        IsAllowed = false,
                        Reason = "Only administrators can modify archived documents",
                        ErrorCode = "ARCHIVED_DOCUMENTS_READ_ONLY"
                    };
                }
            }

            return new WorkflowPermissionResult
            {
                IsAllowed = true,
                Reason = $"User with role {user.Role} can perform {operation} on archived documents"
            };
        }

        private bool IsValidWorkflowTransition(string fromStep, string toStep)
        {
            // Define valid workflow transitions
            var validTransitions = new Dictionary<string, string[]>
            {
                [WorkflowSteps.Draft] = new[] { WorkflowSteps.Review, WorkflowSteps.Archived },
                [WorkflowSteps.Review] = new[] { WorkflowSteps.Draft, WorkflowSteps.Approval, WorkflowSteps.Archived },
                [WorkflowSteps.Approval] = new[] { WorkflowSteps.Review, WorkflowSteps.Published, WorkflowSteps.Archived },
                [WorkflowSteps.Published] = new[] { WorkflowSteps.Archived },
                [WorkflowSteps.Archived] = new[] { WorkflowSteps.Draft } // Only admins can unarchive
            };

            return validTransitions.ContainsKey(fromStep) && validTransitions[fromStep].Contains(toStep);
        }

        private async Task<(bool allowed, string reason)> CanUserPerformTransitionAsync(User user, string fromStep, string toStep, string documentId)
        {
            // Define role-based transition permissions
            var transitionPermissions = new Dictionary<(string from, string to), string[]>
            {
                [(WorkflowSteps.Draft, WorkflowSteps.Review)] = new[] { Roles.Admin, Roles.Manager, Roles.User },
                [(WorkflowSteps.Review, WorkflowSteps.Draft)] = new[] { Roles.Admin, Roles.Manager, Roles.Reviewer },
                [(WorkflowSteps.Review, WorkflowSteps.Approval)] = new[] { Roles.Admin, Roles.Manager, Roles.Reviewer },
                [(WorkflowSteps.Approval, WorkflowSteps.Review)] = new[] { Roles.Admin, Roles.Manager, Roles.Approver },
                [(WorkflowSteps.Approval, WorkflowSteps.Published)] = new[] { Roles.Admin, Roles.Manager, Roles.Approver },
                [(WorkflowSteps.Published, WorkflowSteps.Archived)] = new[] { Roles.Admin, Roles.Manager },
                [(WorkflowSteps.Archived, WorkflowSteps.Draft)] = new[] { Roles.Admin }
            };

            var transitionKey = (fromStep, toStep);
            if (!transitionPermissions.ContainsKey(transitionKey))
            {
                return (false, $"Transition from {fromStep} to {toStep} is not defined");
            }

            var allowedRoles = transitionPermissions[transitionKey];
            if (!allowedRoles.Contains(user.Role))
            {
                return (false, $"Role {user.Role} cannot perform transition from {fromStep} to {toStep}");
            }

            return await Task.FromResult((true, $"User with role {user.Role} can perform transition from {fromStep} to {toStep}"));
        }

        private IEnumerable<string> GetAvailableTransitions(string currentStep, string userRole)
        {
            var transitions = new List<string>();

            // Add all possible transitions from current step
            var allTransitions = new Dictionary<string, string[]>
            {
                [WorkflowSteps.Draft] = new[] { WorkflowSteps.Review },
                [WorkflowSteps.Review] = new[] { WorkflowSteps.Draft, WorkflowSteps.Approval },
                [WorkflowSteps.Approval] = new[] { WorkflowSteps.Review, WorkflowSteps.Published },
                [WorkflowSteps.Published] = new[] { WorkflowSteps.Archived },
                [WorkflowSteps.Archived] = userRole == Roles.Admin ? new[] { WorkflowSteps.Draft } : new string[0]
            };

            if (allTransitions.ContainsKey(currentStep))
            {
                transitions.AddRange(allTransitions[currentStep]);
            }

            return transitions;
        }

        private string GetWorkflowStepDisplayName(string step)
        {
            return step switch
            {
                WorkflowSteps.Draft => "Draft",
                WorkflowSteps.Review => "Under Review",
                WorkflowSteps.Approval => "Pending Approval",
                WorkflowSteps.Published => "Published",
                WorkflowSteps.Archived => "Archived",
                _ => step
            };
        }

        private string GetWorkflowStepDescription(string step)
        {
            return step switch
            {
                WorkflowSteps.Draft => "Document is in draft state and can be edited",
                WorkflowSteps.Review => "Document is under review by designated reviewers",
                WorkflowSteps.Approval => "Document is pending approval from authorized approvers",
                WorkflowSteps.Published => "Document is published and available for use",
                WorkflowSteps.Archived => "Document is archived and read-only",
                _ => $"Document is in {step} state"
            };
        }

        private string GetRequiredRoleForStep(string step)
        {
            return step switch
            {
                WorkflowSteps.Draft => Roles.User,
                WorkflowSteps.Review => Roles.Reviewer,
                WorkflowSteps.Approval => Roles.Approver,
                WorkflowSteps.Published => Roles.Manager,
                WorkflowSteps.Archived => Roles.Admin,
                _ => Roles.User
            };
        }

        private IEnumerable<WorkflowValidationRule> GetAdminWorkflowRules()
        {
            return new[]
            {
                new WorkflowValidationRule
                {
                    RuleName = "AdminFullAccess",
                    Description = "Administrators have full access to all workflow operations",
                    AllowedOperations = Enum.GetValues<DocumentOperation>(),
                    AllowedSteps = new[] { WorkflowSteps.Draft, WorkflowSteps.Review, WorkflowSteps.Approval, WorkflowSteps.Published, WorkflowSteps.Archived }
                }
            };
        }

        private IEnumerable<WorkflowValidationRule> GetManagerWorkflowRules()
        {
            return new[]
            {
                new WorkflowValidationRule
                {
                    RuleName = "ManagerAccess",
                    Description = "Managers can perform most operations except on archived documents",
                    AllowedOperations = Enum.GetValues<DocumentOperation>(),
                    AllowedSteps = new[] { WorkflowSteps.Draft, WorkflowSteps.Review, WorkflowSteps.Approval, WorkflowSteps.Published }
                }
            };
        }

        private IEnumerable<WorkflowValidationRule> GetReviewerWorkflowRules()
        {
            return new[]
            {
                new WorkflowValidationRule
                {
                    RuleName = "ReviewerAccess",
                    Description = "Reviewers can read all documents and modify documents in review",
                    AllowedOperations = new[] { DocumentOperation.Read, DocumentOperation.Update },
                    AllowedSteps = new[] { WorkflowSteps.Draft, WorkflowSteps.Review, WorkflowSteps.Approval, WorkflowSteps.Published }
                }
            };
        }

        private IEnumerable<WorkflowValidationRule> GetApproverWorkflowRules()
        {
            return new[]
            {
                new WorkflowValidationRule
                {
                    RuleName = "ApproverAccess",
                    Description = "Approvers can read all documents and modify documents in approval",
                    AllowedOperations = new[] { DocumentOperation.Read, DocumentOperation.Update },
                    AllowedSteps = new[] { WorkflowSteps.Draft, WorkflowSteps.Review, WorkflowSteps.Approval, WorkflowSteps.Published }
                }
            };
        }

        private IEnumerable<WorkflowValidationRule> GetUserWorkflowRules()
        {
            return new[]
            {
                new WorkflowValidationRule
                {
                    RuleName = "UserAccess",
                    Description = "Users can modify their own documents in draft state",
                    AllowedOperations = Enum.GetValues<DocumentOperation>(),
                    AllowedSteps = new[] { WorkflowSteps.Draft }
                }
            };
        }

        private IEnumerable<WorkflowValidationRule> GetDefaultWorkflowRules()
        {
            return new[]
            {
                new WorkflowValidationRule
                {
                    RuleName = "DefaultAccess",
                    Description = "Default users have read-only access",
                    AllowedOperations = new[] { DocumentOperation.Read },
                    AllowedSteps = new[] { WorkflowSteps.Published }
                }
            };
        }
    }
}