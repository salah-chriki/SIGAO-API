namespace sigao.api.DTOs
{
    /// <summary>
    /// Document operations that can be validated against workflow
    /// </summary>
    public enum DocumentOperation
    {
        Read,
        Update,
        Delete,
        Download,
        Upload,
        Share,
        Comment,
        Approve,
        Reject
    }

    /// <summary>
    /// Result of workflow permission validation
    /// </summary>
    public class WorkflowPermissionResult
    {
        /// <summary>
        /// Whether the operation is allowed
        /// </summary>
        public bool IsAllowed { get; set; }

        /// <summary>
        /// Reason for the permission decision
        /// </summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>
        /// Error code if operation is not allowed
        /// </summary>
        public string? ErrorCode { get; set; }

        /// <summary>
        /// Additional context information
        /// </summary>
        public Dictionary<string, object>? Context { get; set; }
    }

    /// <summary>
    /// Information about a workflow step
    /// </summary>
    public class WorkflowStepInfo
    {
        /// <summary>
        /// Internal step name
        /// </summary>
        public string StepName { get; set; } = string.Empty;

        /// <summary>
        /// Display name for the step
        /// </summary>
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Description of the workflow step
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Required role to access this step
        /// </summary>
        public string RequiredRole { get; set; } = string.Empty;

        /// <summary>
        /// Whether this is the current step
        /// </summary>
        public bool IsCurrentStep { get; set; }

        /// <summary>
        /// Available actions in this step
        /// </summary>
        public IEnumerable<string> AvailableActions { get; set; } = new List<string>();
    }

    /// <summary>
    /// Workflow validation rule
    /// </summary>
    public class WorkflowValidationRule
    {
        /// <summary>
        /// Name of the validation rule
        /// </summary>
        public string RuleName { get; set; } = string.Empty;

        /// <summary>
        /// Description of the rule
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Operations allowed by this rule
        /// </summary>
        public IEnumerable<DocumentOperation> AllowedOperations { get; set; } = new List<DocumentOperation>();

        /// <summary>
        /// Workflow steps where this rule applies
        /// </summary>
        public IEnumerable<string> AllowedSteps { get; set; } = new List<string>();

        /// <summary>
        /// Additional conditions for the rule
        /// </summary>
        public Dictionary<string, object>? Conditions { get; set; }
    }

    /// <summary>
    /// Request to validate workflow permission
    /// </summary>
    public class WorkflowPermissionRequest
    {
        /// <summary>
        /// Document ID to validate
        /// </summary>
        public string DocumentId { get; set; } = string.Empty;

        /// <summary>
        /// User ID performing the operation
        /// </summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Operation to validate
        /// </summary>
        public DocumentOperation Operation { get; set; }

        /// <summary>
        /// Current workflow step (optional)
        /// </summary>
        public string? WorkflowStep { get; set; }

        /// <summary>
        /// Additional context for validation
        /// </summary>
        public Dictionary<string, object>? Context { get; set; }
    }

    /// <summary>
    /// Request to validate workflow transition
    /// </summary>
    public class WorkflowTransitionRequest
    {
        /// <summary>
        /// Document ID
        /// </summary>
        public string DocumentId { get; set; } = string.Empty;

        /// <summary>
        /// User ID performing the transition
        /// </summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Current workflow step
        /// </summary>
        public string FromStep { get; set; } = string.Empty;

        /// <summary>
        /// Target workflow step
        /// </summary>
        public string ToStep { get; set; } = string.Empty;

        /// <summary>
        /// Reason for the transition
        /// </summary>
        public string? Reason { get; set; }

        /// <summary>
        /// Additional context for the transition
        /// </summary>
        public Dictionary<string, object>? Context { get; set; }
    }

    /// <summary>
    /// Response containing workflow steps information
    /// </summary>
    public class WorkflowStepsResponse
    {
        /// <summary>
        /// Available workflow steps
        /// </summary>
        public IEnumerable<WorkflowStepInfo> Steps { get; set; } = new List<WorkflowStepInfo>();

        /// <summary>
        /// Current workflow step
        /// </summary>
        public string? CurrentStep { get; set; }
    }

    /// <summary>
    /// Response containing workflow rules
    /// </summary>
    public class WorkflowRulesResponse
    {
        /// <summary>
        /// Workflow validation rules
        /// </summary>
        public IEnumerable<WorkflowValidationRule> Rules { get; set; } = new List<WorkflowValidationRule>();

        /// <summary>
        /// Role these rules apply to
        /// </summary>
        public string Role { get; set; } = string.Empty;
    }
}
