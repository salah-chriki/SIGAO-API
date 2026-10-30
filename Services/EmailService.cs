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
                    SubjectEncoding = System.Text.Encoding.UTF8,
                    BodyEncoding = System.Text.Encoding.UTF8,
                };

                // Provide both a plain-text and an HTML view. Order matters: the
                // last alternate view is the client's preferred one (HTML), while
                // the text/plain view improves accessibility and deliverability.
                mailMessage.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
                    GeneratePasswordResetEmailText(resetToken),
                    System.Text.Encoding.UTF8,
                    "text/plain"));
                mailMessage.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
                    GeneratePasswordResetEmailBody(resetToken),
                    System.Text.Encoding.UTF8,
                    "text/html"));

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

        private string BuildResetUrl(string resetToken)
        {
            var encResetToken = Uri.EscapeDataString(resetToken);
            var frontendBaseUrl = _configuration.GetSection("Frontend")["BaseUrl"] ?? "http://localhost:3000";
            return $"{frontendBaseUrl}/reset-password?token={encResetToken}";
        }

        private string GeneratePasswordResetEmailBody(string resetToken)
        {
            var resetUrl = BuildResetUrl(resetToken);
            var year = DateTime.UtcNow.Year;

            // Email HTML must use table-based layout + inline styles: Gmail/Outlook
            // strip <style> blocks and don't support flexbox/grid. Keep width <= 600px.
            return $@"<!DOCTYPE html>
<html lang=""fr"">
<head>
    <meta charset=""utf-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <meta http-equiv=""X-UA-Compatible"" content=""IE=edge"">
    <title>Réinitialisation de votre mot de passe</title>
</head>
<body style=""margin:0; padding:0; background-color:#f2f4f7; -webkit-font-smoothing:antialiased;"">
    <!-- Preheader (hidden preview text shown in the inbox list) -->
    <div style=""display:none; max-height:0; overflow:hidden; opacity:0; mso-hide:all;"">
        Réinitialisez votre mot de passe SIGAO. Ce lien expire dans 1 heure.
    </div>

    <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background-color:#f2f4f7;"">
        <tr>
            <td align=""center"" style=""padding:24px 12px;"">

                <table role=""presentation"" width=""600"" cellpadding=""0"" cellspacing=""0"" style=""width:100%; max-width:600px; background-color:#ffffff; border-radius:10px; overflow:hidden; border:1px solid #e5e9f0;"">

                    <!-- Header / brand -->
                    <tr>
                        <td style=""background-color:#1a56db; padding:28px 32px; text-align:center;"">
                            <div style=""font-family:'Segoe UI',Arial,Helvetica,sans-serif; font-size:24px; font-weight:700; letter-spacing:2px; color:#ffffff;"">SIGAO</div>
                            <div style=""font-family:'Segoe UI',Arial,Helvetica,sans-serif; font-size:12px; color:#c7d7fb; margin-top:4px;"">Système de Gestion des Appels d'Offres</div>
                        </td>
                    </tr>

                    <!-- Body -->
                    <tr>
                        <td style=""padding:36px 32px 8px 32px; font-family:'Segoe UI',Arial,Helvetica,sans-serif; color:#1f2933;"">
                            <h1 style=""margin:0 0 16px 0; font-size:20px; font-weight:600; color:#111827;"">Réinitialisation de votre mot de passe</h1>
                            <p style=""margin:0 0 16px 0; font-size:15px; line-height:1.6; color:#374151;"">Bonjour,</p>
                            <p style=""margin:0 0 24px 0; font-size:15px; line-height:1.6; color:#374151;"">
                                Une demande de réinitialisation de mot de passe a été faite pour votre compte. Cliquez sur le bouton ci-dessous pour définir un nouveau mot de passe.
                            </p>
                        </td>
                    </tr>

                    <!-- CTA button (bulletproof) -->
                    <tr>
                        <td style=""padding:0 32px 28px 32px;"" align=""center"">
                            <table role=""presentation"" cellpadding=""0"" cellspacing=""0"" style=""margin:0 auto;"">
                                <tr>
                                    <td align=""center"" bgcolor=""#1a56db"" style=""border-radius:8px;"">
                                        <a href=""{resetUrl}"" target=""_blank"" style=""display:inline-block; padding:14px 34px; font-family:'Segoe UI',Arial,Helvetica,sans-serif; font-size:16px; font-weight:600; color:#ffffff; text-decoration:none; border-radius:8px;"">Réinitialiser le mot de passe</a>
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>

                    <!-- Fallback link -->
                    <tr>
                        <td style=""padding:0 32px 24px 32px; font-family:'Segoe UI',Arial,Helvetica,sans-serif;"">
                            <p style=""margin:0 0 8px 0; font-size:13px; color:#6b7280;"">Si le bouton ne fonctionne pas, copiez-collez ce lien dans votre navigateur :</p>
                            <p style=""margin:0; font-size:13px; word-break:break-all;""><a href=""{resetUrl}"" target=""_blank"" style=""color:#1a56db; text-decoration:underline;"">{resetUrl}</a></p>
                        </td>
                    </tr>

                    <!-- Expiry notice -->
                    <tr>
                        <td style=""padding:0 32px 28px 32px;"">
                            <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background-color:#fff8eb; border:1px solid #fde4b0; border-radius:8px;"">
                                <tr>
                                    <td style=""padding:14px 18px; font-family:'Segoe UI',Arial,Helvetica,sans-serif; font-size:14px; color:#92510a;"">
                                        ⏱ <strong>Ce lien expirera dans 1 heure</strong> pour des raisons de sécurité.
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>

                    <!-- Security note -->
                    <tr>
                        <td style=""padding:0 32px 32px 32px; font-family:'Segoe UI',Arial,Helvetica,sans-serif;"">
                            <p style=""margin:0; font-size:13px; line-height:1.6; color:#6b7280;"">
                                Si vous n'êtes pas à l'origine de cette demande, ignorez simplement cet email — votre mot de passe restera inchangé.
                            </p>
                        </td>
                    </tr>

                    <!-- Footer -->
                    <tr>
                        <td style=""background-color:#f8fafc; padding:20px 32px; text-align:center; border-top:1px solid #e5e9f0;"">
                            <p style=""margin:0 0 4px 0; font-family:'Segoe UI',Arial,Helvetica,sans-serif; font-size:13px; color:#374151;"">Cordialement,<br>L'équipe SIGAO</p>
                            <p style=""margin:8px 0 0 0; font-family:'Segoe UI',Arial,Helvetica,sans-serif; font-size:11px; color:#9ca3af;"">Ceci est un message automatique, merci de ne pas y répondre.<br>&copy; {year} SIGAO — ONSSA</p>
                        </td>
                    </tr>

                </table>

            </td>
        </tr>
    </table>
</body>
</html>";
        }

        private string GeneratePasswordResetEmailText(string resetToken)
        {
            var resetUrl = BuildResetUrl(resetToken);
            var year = DateTime.UtcNow.Year;

            return
$@"Réinitialisation de votre mot de passe SIGAO

Bonjour,

Une demande de réinitialisation de mot de passe a été faite pour votre compte.

Pour définir un nouveau mot de passe, ouvrez le lien suivant :
{resetUrl}

Ce lien expirera dans 1 heure pour des raisons de sécurité.

Si vous n'êtes pas à l'origine de cette demande, ignorez simplement cet email : votre mot de passe restera inchangé.

Cordialement,
L'équipe SIGAO

---
Ceci est un message automatique, merci de ne pas y répondre.
(c) {year} SIGAO - ONSSA";
        }
    }
}