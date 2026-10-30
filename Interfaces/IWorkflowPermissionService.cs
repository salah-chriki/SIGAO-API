using sigao.api.DTOs;

namespace sigao.api.Interfaces
{
    /// <summary>
    /// Service interface for workflow-based permission validation
    /// </summary>
    public interface IWorkflowPermissionService
    {
        /// <summary>
        /// Validates if a user can perform a document operation based on workflow context
        /// </summary>
        /// <param name="documentId">The document ID</param>
        /// <param name="userId">The user ID</param>
        /// <param name="operation">The operation to validate</param>
        /// <param name="workflowStep">Optional workflow step context</param>
        /// <returns>Workflow permission validation result</returns>
        Task<WorkflowPermissionResult> ValidateDocumentOperationAsync(
            string documentId, 
            string userId, 
            DocumentOperation operation, 
            string? workflowStep = null);

        /// <summary>
        /// Validates if a user can transition a document to a specific workflow step
        /// </summary>
        /// <param name="documentId">The document ID</param>
        /// <param name="userId">The user ID</param>
        /// <param name="fromStep">Current workflow step</param>
        /// <param name="toStep">Target workflow step</param>
        /// <returns>Workflow permission validation result</returns>
        Task<WorkflowPermissionResult> ValidateWorkflowTransitionAsync(
            string documentId, 
            string userId, 
            string fromStep, 
            string toStep);

        /// <summary>
        /// Gets all available workflow steps for a document based on current state and user role
        /// </summary>
        /// <param name="documentId">The document ID</param>
        /// <param name="userId">The user ID</param>
        /// <returns>Available workflow steps</returns>
        Task<IEnumerable<WorkflowStepInfo>> GetAvailableWorkflowStepsAsync(string documentId, string userId);

        /// <summary>
        /// Gets workflow validation rules for a specific role
        /// </summary>
        /// <param name="role">The user role</param>
        /// <returns>Workflow validation rules</returns>
        Task<IEnumerable<WorkflowValidationRule>> GetWorkflowRulesForRoleAsync(string role);
    }
}