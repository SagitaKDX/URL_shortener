using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace shortenerURL_vibing.Models
{
    /*
     * EmailVerificationToken model represents email verification tokens for user registration
     * Contains token information, expiration dates, and usage tracking
     * Links to User model for email verification workflow
     * Supports token-based email confirmation with expiration and single-use security
     */
    public class EmailVerificationToken
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [Display(Name = "User ID")]
        public Guid UserId { get; set; }

        [Required]
        [StringLength(255, ErrorMessage = "Token cannot exceed 255 characters")]
        [Display(Name = "Verification Token")]
        public string Token { get; set; } = string.Empty;

        [Display(Name = "Sent Date")]
        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        [Display(Name = "Expires Date")]
        public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddHours(24);

        [Display(Name = "Is Used")]
        public bool Used { get; set; } = false;

        [StringLength(100, ErrorMessage = "Method type cannot exceed 100 characters")]
        [Display(Name = "Method Type")]
        public string? MethodType { get; set; } = "EmailVerification";

        // Navigation property to User
        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;
    }
} 