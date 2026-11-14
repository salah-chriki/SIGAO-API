using System.Threading.Channels;
using sigao.api.Exceptions;
using sigao.api.Interfaces;
using sigao.api.Logging;

namespace sigao.api.Services
{
    public interface IPasswordResetMailer
    {
        /// <summary>Queues the e-mail and returns at once; a background worker sends it.</summary>
        void Enqueue(string email, string resetToken);
    }

    /// <summary>
    /// Password-reset e-mails are sent after POST /api/auth/forgot-password has answered (security audit 2026-11-14):
    /// awaiting the mail server made the answer slower for an address with an account than for an unknown one, which
    /// told the caller which addresses exist. A queued e-mail is lost if the API stops before sending it; the user
    /// asks again. Delivery failures are logged here (EmailService logs the SMTP detail).
    /// </summary>
    public sealed class PasswordResetMailer(IServiceScopeFactory scopes, ILogger<PasswordResetMailer> logger)
        : BackgroundService, IPasswordResetMailer
    {
        private readonly Channel<(string Email, string Token)> _queue = Channel.CreateBounded<(string, string)>(
            new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

        public void Enqueue(string email, string resetToken)
        {
            if (!_queue.Writer.TryWrite((email, resetToken)))
                logger.LogError("Password reset e-mail queue is full: the e-mail to {Email} was dropped", email);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var (email, token) in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = scopes.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<IEmailService>().SendPasswordResetEmailAsync(email, token);
                    logger.LogSecurityEvent(LogLevel.Information, SecurityEvents.PasswordResetRequested, "Password reset e-mail sent to {Email}", email);
                }
                catch (EmailDeliveryException)
                {
                    logger.LogSecurityEvent(LogLevel.Warning, SecurityEvents.PasswordResetRequested,
                        "Password reset e-mail could not be delivered to {Email}", email);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // one bad message must not stop the worker
                    logger.LogError(ex, "Unexpected error sending the password reset e-mail to {Email}", email);
                }
            }
        }
    }
}
