namespace sigao.api.Logging
{
    /// <summary>
    /// Security-relevant events: authentication, credential changes, access refusals, account administration.
    /// Each is written with a <c>SecurityEvent</c> property (one of the constants below) and routed, in addition to
    /// the main log, to the dedicated security log (Logging:Security, kept longer). Search them with
    /// <c>SecurityEvent = 'Auth.LoginFailed'</c> and so on.
    /// </summary>
    public static class SecurityEvents
    {
        public const string PropertyName = "SecurityEvent";

        public const string LoginSucceeded = "Auth.LoginSucceeded";
        public const string LoginFailed = "Auth.LoginFailed";
        public const string AccountLocked = "Auth.AccountLocked";
        public const string Logout = "Auth.Logout";
        public const string TokenRejected = "Auth.TokenRejected";
        public const string RateLimited = "Auth.RateLimited";
        public const string PasswordChanged = "Auth.PasswordChanged";
        public const string PasswordChangeFailed = "Auth.PasswordChangeFailed";
        public const string PasswordResetRequested = "Auth.PasswordResetRequested";
        public const string PasswordResetCompleted = "Auth.PasswordResetCompleted";
        public const string PasswordResetFailed = "Auth.PasswordResetFailed";
        public const string AccessDenied = "Authz.AccessDenied";
        public const string OwnershipViolation = "Authz.OwnershipViolation";
        public const string MalwareDetected = "Upload.MalwareDetected";
        public const string UserAdministration = "Admin.UserChange";
    }

    public static class SecurityLogExtensions
    {
        /// <summary>
        /// Writes <paramref name="messageTemplate"/> tagged as security event <paramref name="securityEvent"/>.
        /// Use structured placeholders, never interpolation: values are masked and indexed per property.
        /// </summary>
        public static void LogSecurityEvent(this ILogger logger, LogLevel level, string securityEvent,
            string messageTemplate, params object?[] args)
        {
            if (!logger.IsEnabled(level)) return;
            using (logger.BeginScope(new Dictionary<string, object> { [SecurityEvents.PropertyName] = securityEvent }))
            {
#pragma warning disable CA2254 // the template is a constant at every call site of this helper
                logger.Log(level, messageTemplate, args);
#pragma warning restore CA2254
            }
        }
    }
}
