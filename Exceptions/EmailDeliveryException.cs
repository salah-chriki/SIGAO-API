namespace sigao.api.Exceptions
{
    /// <summary>
    /// An e-mail could not be handed to the SMTP server (server down, refused, misconfigured). Not the caller's fault
    /// and usually temporary: DocumentApiExceptionMiddleware answers 503 SERVICE_UNAVAILABLE, retryable.
    /// </summary>
    public sealed class EmailDeliveryException : Exception
    {
        public EmailDeliveryException(string message, Exception? innerException = null)
            : base(message, innerException)
        {
        }
    }
}
