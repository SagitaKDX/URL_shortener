namespace shortenerURL_vibing.Services
{
    /*
     * Interface defining email sending operations for the application
     * Handles email verification, password reset, and general email functionality
     * Supports template-based email generation and SMTP configuration
     * Provides methods for sending verification emails with token-based links
     */
    public interface IEmailService
    {
        // Email verification methods
        Task<bool> SendVerificationEmailAsync(string email, string verificationToken, string baseUrl);
        Task<bool> SendPasswordResetEmailAsync(string email, string resetToken, string baseUrl);
        
        // General email methods
        Task<bool> SendEmailAsync(string to, string subject, string body, bool isHtml = true);
        Task<bool> SendBulkEmailAsync(List<string> recipients, string subject, string body, bool isHtml = true);
        
        // Template methods
        string GenerateVerificationEmailTemplate(string verificationUrl, string userName);
        string GeneratePasswordResetEmailTemplate(string resetUrl, string userName);
        string GenerateWelcomeEmailTemplate(string userName);
        
        // Configuration validation
        bool IsConfigured();
    }
} 