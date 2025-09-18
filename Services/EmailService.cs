using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using sigao.api.Interfaces;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace sigao.api.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendPasswordResetEmailAsync(string email, string resetToken)
        {
            try
            {
                var smtpSettings = _configuration.GetSection("Smtp");
                var fromEmail = smtpSettings["FromEmail"];
                var fromName = smtpSettings["FromName"];

                if (string.IsNullOrEmpty(fromEmail) || string.IsNullOrEmpty(fromName))
                {
                    _logger.LogWarning("SMTP settings are not properly configured. Email will not be sent.");
                    return;
                }

                var smtpClient = new SmtpClient(smtpSettings["Host"] ?? "localhost")
                {
                    Port = int.Parse(smtpSettings["Port"] ?? "25"),
                    Credentials = new NetworkCredential(
                        smtpSettings["Username"] ?? "", 
                        smtpSettings["Password"] ?? ""),
                    EnableSsl = bool.Parse(smtpSettings["EnableSsl"] ?? "false")
                };

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail, fromName),
                    Subject = "Réinitialisation de votre mot de passe SIGAO",
                    IsBodyHtml = true,
                    Body = GeneratePasswordResetEmailBody(resetToken)
                };

                mailMessage.To.Add(email);

                await smtpClient.SendMailAsync(mailMessage);
                _logger.LogInformation("Password reset email sent successfully to {Email}", email);
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Failed to send password reset email to {Email}", email);
                throw new System.Exception("Failed to send password reset email", ex);
            }
        }

        private string GeneratePasswordResetEmailBody(string resetToken)
        {
            var encResetToken = Uri.EscapeDataString(resetToken);
            var frontendBaseUrl = _configuration.GetSection("Frontend")["BaseUrl"] ?? "http://localhost:3000";
            var resetUrl = $"{frontendBaseUrl}/reset-password?token={encResetToken}";
            
            return $@"
                <html>
                <body>
                    <h2>Réinitialisation de votre mot de passe</h2>
                    <p>Vous recevez cet email parce qu'une demande de réinitialisation de mot de passe a été faite pour votre compte.</p>
                    <p>Pour réinitialiser votre mot de passe, cliquez sur le lien ci-dessous :</p>
                    <p><a href='{resetUrl}' style='background-color: #007bff; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>Réinitialiser le mot de passe</a></p>
                    <p>Si le bouton ne fonctionne pas, copiez et collez le lien suivant dans votre navigateur :</p>
                    <p>{resetUrl}</p>
                    <p><strong>Ce lien expirera dans 1 heure.</strong></p>
                    <p>Si vous n'avez pas demandé cette réinitialisation, vous pouvez ignorer cet email.</p>
                    <br>
                    <p>Cordialement,<br>L'équipe SIGAO</p>
                </body>
                </html>";
        }
    }
}