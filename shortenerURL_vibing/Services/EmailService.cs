using System.Net;
using System.Net.Mail;
using System.Text;

namespace shortenerURL_vibing.Services
{
    /*
     * EmailService implementation providing SMTP-based email functionality
     * Handles email verification, password reset, and general email operations
     * Uses configurable SMTP settings from appsettings.json
     * Includes HTML email templates and proper error handling for email delivery
     */
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        // Email verification methods
        public async Task<bool> SendVerificationEmailAsync(string email, string verificationToken, string baseUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(verificationToken) || string.IsNullOrWhiteSpace(baseUrl))
                {
                    _logger.LogError("Missing required parameters for verification email");
                    return false;
                }

                var verificationUrl = $"{baseUrl}/Account/VerifyEmail?token={verificationToken}";
                var userName = email.Split('@')[0]; // Use email prefix as default name
                var subject = "Verify Your Email Address";
                var body = GenerateVerificationEmailTemplate(verificationUrl, userName);

                return await SendEmailAsync(email, subject, body, true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while sending verification email to {Email}", email);
                return false;
            }
        }

        public async Task<bool> SendPasswordResetEmailAsync(string email, string resetToken, string baseUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(resetToken) || string.IsNullOrWhiteSpace(baseUrl))
                {
                    _logger.LogError("Missing required parameters for password reset email");
                    return false;
                }

                var resetUrl = $"{baseUrl}/reset-password?token={resetToken}";
                var userName = email.Split('@')[0];
                var subject = "Reset Your Password";
                var body = GeneratePasswordResetEmailTemplate(resetUrl, userName);

                return await SendEmailAsync(email, subject, body, true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while sending password reset email to {Email}", email);
                return false;
            }
        }

        // General email methods
        public async Task<bool> SendEmailAsync(string to, string subject, string body, bool isHtml = true)
        {
            try
            {
                if (!IsConfigured())
                {
                    _logger.LogWarning("Email service is not properly configured");
                    return false;
                }

                var smtpHost = _configuration["EmailSettings:SmtpHost"];
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
                var smtpUsername = _configuration["EmailSettings:SmtpUsername"];
                var smtpPassword = _configuration["EmailSettings:SmtpPassword"];
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? "";
                var fromName = _configuration["EmailSettings:FromName"] ?? "URL Shortener";
                var enableSsl = bool.Parse(_configuration["EmailSettings:EnableSsl"] ?? "true");

                // Validate email addresses
                if (string.IsNullOrWhiteSpace(to) || !IsValidEmail(to))
                {
                    _logger.LogError("Invalid recipient email address: {Email}", to);
                    return false;
                }

                if (string.IsNullOrWhiteSpace(fromEmail) || !IsValidEmail(fromEmail))
                {
                    _logger.LogError("Invalid sender email address: {FromEmail}", fromEmail);
                    return false;
                }

                using var client = new SmtpClient(smtpHost, smtpPort);
                client.Credentials = new NetworkCredential(smtpUsername, smtpPassword);
                client.EnableSsl = enableSsl;
                client.Timeout = 30000; // 30 seconds timeout

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromEmail, fromName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = isHtml
                };

                mailMessage.To.Add(to);

                await client.SendMailAsync(mailMessage);
                
                _logger.LogInformation("Email sent successfully to {Email}", to);
                return true;
            }
            catch (SmtpException smtpEx)
            {
                _logger.LogError(smtpEx, "SMTP error occurred while sending email to {Email}. StatusCode: {StatusCode}", 
                    to, smtpEx.StatusCode);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while sending email to {Email}", to);
                return false;
            }
        }

        public async Task<bool> SendBulkEmailAsync(List<string> recipients, string subject, string body, bool isHtml = true)
        {
            try
            {
                if (recipients == null || !recipients.Any())
                {
                    _logger.LogWarning("No recipients provided for bulk email");
                    return false;
                }

                var tasks = recipients.Select(recipient => SendEmailAsync(recipient, subject, body, isHtml));
                var results = await Task.WhenAll(tasks);
                
                var successCount = results.Count(r => r);
                _logger.LogInformation("Bulk email completed. Success: {SuccessCount}/{TotalCount}", 
                    successCount, recipients.Count);
                
                return results.All(result => result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred during bulk email send");
                return false;
            }
        }

        // Template methods
        public string GenerateVerificationEmailTemplate(string verificationUrl, string userName)
        {
            var template = new StringBuilder();
            template.AppendLine("<!DOCTYPE html>");
            template.AppendLine("<html>");
            template.AppendLine("<head>");
            template.AppendLine("    <meta charset='utf-8'>");
            template.AppendLine("    <meta name='viewport' content='width=device-width, initial-scale=1.0'>");
            template.AppendLine("    <title>Verify Your Email</title>");
            template.AppendLine("    <style>");
            template.AppendLine("        body { font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }");
            template.AppendLine("        .container { background: #f9f9f9; padding: 30px; border-radius: 10px; }");
            template.AppendLine("        .header { text-align: center; margin-bottom: 30px; }");
            template.AppendLine("        .btn { display: inline-block; background: #007bff; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }");
            template.AppendLine("        .btn:hover { background: #0056b3; }");
            template.AppendLine("        .footer { margin-top: 30px; text-align: center; font-size: 12px; color: #666; }");
            template.AppendLine("    </style>");
            template.AppendLine("</head>");
            template.AppendLine("<body>");
            template.AppendLine("    <div class='container'>");
            template.AppendLine("        <div class='header'>");
            template.AppendLine("            <h1>Welcome to URL Shortener!</h1>");
            template.AppendLine("        </div>");
            template.AppendLine($"        <p>Hello {userName},</p>");
            template.AppendLine("        <p>Thank you for registering with our URL Shortener service. To complete your registration and activate your account, please verify your email address by clicking the button below:</p>");
            template.AppendLine($"        <div style='text-align: center;'>");
            template.AppendLine($"            <a href='{verificationUrl}' class='btn'>Verify Email Address</a>");
            template.AppendLine("        </div>");
            template.AppendLine("        <p>If the button doesn't work, you can also copy and paste the following link into your browser:</p>");
            template.AppendLine($"        <p style='word-break: break-all; background: #f0f0f0; padding: 10px; border-radius: 5px;'>{verificationUrl}</p>");
            template.AppendLine("        <p><strong>Important:</strong> This verification link will expire in 24 hours for security reasons.</p>");
            template.AppendLine("        <p>If you didn't create an account with us, please ignore this email.</p>");
            template.AppendLine("        <div class='footer'>");
            template.AppendLine("            <p>Best regards,<br>The URL Shortener Team</p>");
            template.AppendLine("        </div>");
            template.AppendLine("    </div>");
            template.AppendLine("</body>");
            template.AppendLine("</html>");

            return template.ToString();
        }

        public string GeneratePasswordResetEmailTemplate(string resetUrl, string userName)
        {
            var template = new StringBuilder();
            template.AppendLine("<!DOCTYPE html>");
            template.AppendLine("<html>");
            template.AppendLine("<head>");
            template.AppendLine("    <meta charset='utf-8'>");
            template.AppendLine("    <meta name='viewport' content='width=device-width, initial-scale=1.0'>");
            template.AppendLine("    <title>Reset Your Password</title>");
            template.AppendLine("    <style>");
            template.AppendLine("        body { font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }");
            template.AppendLine("        .container { background: #f9f9f9; padding: 30px; border-radius: 10px; }");
            template.AppendLine("        .header { text-align: center; margin-bottom: 30px; }");
            template.AppendLine("        .btn { display: inline-block; background: #dc3545; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; margin: 20px 0; }");
            template.AppendLine("        .btn:hover { background: #c82333; }");
            template.AppendLine("        .footer { margin-top: 30px; text-align: center; font-size: 12px; color: #666; }");
            template.AppendLine("    </style>");
            template.AppendLine("</head>");
            template.AppendLine("<body>");
            template.AppendLine("    <div class='container'>");
            template.AppendLine("        <div class='header'>");
            template.AppendLine("            <h1>Password Reset Request</h1>");
            template.AppendLine("        </div>");
            template.AppendLine($"        <p>Hello {userName},</p>");
            template.AppendLine("        <p>We received a request to reset your password. If you made this request, click the button below to reset your password:</p>");
            template.AppendLine($"        <div style='text-align: center;'>");
            template.AppendLine($"            <a href='{resetUrl}' class='btn'>Reset Password</a>");
            template.AppendLine("        </div>");
            template.AppendLine("        <p>If the button doesn't work, you can also copy and paste the following link into your browser:</p>");
            template.AppendLine($"        <p style='word-break: break-all; background: #f0f0f0; padding: 10px; border-radius: 5px;'>{resetUrl}</p>");
            template.AppendLine("        <p><strong>Important:</strong> This reset link will expire in 1 hour for security reasons.</p>");
            template.AppendLine("        <p>If you didn't request a password reset, please ignore this email and your password will remain unchanged.</p>");
            template.AppendLine("        <div class='footer'>");
            template.AppendLine("            <p>Best regards,<br>The URL Shortener Team</p>");
            template.AppendLine("        </div>");
            template.AppendLine("    </div>");
            template.AppendLine("</body>");
            template.AppendLine("</html>");

            return template.ToString();
        }

        public string GenerateWelcomeEmailTemplate(string userName)
        {
            var template = new StringBuilder();
            template.AppendLine("<!DOCTYPE html>");
            template.AppendLine("<html>");
            template.AppendLine("<head>");
            template.AppendLine("    <meta charset='utf-8'>");
            template.AppendLine("    <meta name='viewport' content='width=device-width, initial-scale=1.0'>");
            template.AppendLine("    <title>Welcome!</title>");
            template.AppendLine("    <style>");
            template.AppendLine("        body { font-family: Arial, sans-serif; line-height: 1.6; color: #333; max-width: 600px; margin: 0 auto; padding: 20px; }");
            template.AppendLine("        .container { background: #f9f9f9; padding: 30px; border-radius: 10px; }");
            template.AppendLine("        .header { text-align: center; margin-bottom: 30px; }");
            template.AppendLine("        .footer { margin-top: 30px; text-align: center; font-size: 12px; color: #666; }");
            template.AppendLine("    </style>");
            template.AppendLine("</head>");
            template.AppendLine("<body>");
            template.AppendLine("    <div class='container'>");
            template.AppendLine("        <div class='header'>");
            template.AppendLine("            <h1>Welcome to URL Shortener!</h1>");
            template.AppendLine("        </div>");
            template.AppendLine($"        <p>Hello {userName},</p>");
            template.AppendLine("        <p>Your email has been successfully verified and your account is now active!</p>");
            template.AppendLine("        <p>You can now start using our URL shortening service to create short, manageable links for your long URLs.</p>");
            template.AppendLine("        <p>Thank you for joining us!</p>");
            template.AppendLine("        <div class='footer'>");
            template.AppendLine("            <p>Best regards,<br>The URL Shortener Team</p>");
            template.AppendLine("        </div>");
            template.AppendLine("    </div>");
            template.AppendLine("</body>");
            template.AppendLine("</html>");

            return template.ToString();
        }

        // Configuration validation
        public bool IsConfigured()
        {
            var requiredSettings = new[]
            {
                "EmailSettings:SmtpHost",
                "EmailSettings:SmtpPort",
                "EmailSettings:SmtpUsername",
                "EmailSettings:SmtpPassword",
                "EmailSettings:FromEmail"
            };

            return requiredSettings.All(setting => !string.IsNullOrEmpty(_configuration[setting]));
        }

        // Helper method to validate email addresses
        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            try
            {
                var addr = new MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
    }
} 