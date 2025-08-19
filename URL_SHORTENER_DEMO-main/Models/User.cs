using System.ComponentModel.DataAnnotations;

namespace shortenerURL_vibing.Models
{
    /*
     * User model represents the main user entity in the system
     * Contains authentication fields and user profile information
     * Uses GUID as primary key for better security and scalability
     * Includes email confirmation and account activation features
     */
    public class User
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        [StringLength(255, ErrorMessage = "Email cannot exceed 255 characters")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [StringLength(255, ErrorMessage = "Password hash cannot exceed 255 characters")]
        [Display(Name = "Password Hash")]
        public string PasswordHash { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Display name cannot exceed 100 characters")]
        [Display(Name = "Display Name")]
        public string? DisplayName { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Created Date")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Display(Name = "Email Confirmed")]
        public bool EmailConfirmed { get; set; } = false;

        [Display(Name = "Google OAuth ID")]
        public string? GoogleOAuthId { get; set; }

        [Display(Name = "Is OAuth User")]
        public bool IsOAuthUser { get; set; } = false;

        // Navigation property for user roles (many-to-many relationship)
        public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();

        // Navigation property for URLs created by this user (legacy)
        public virtual ICollection<UrlModel> Urls { get; set; } = new List<UrlModel>();

        // Navigation property for saved URLs by this user (new system)
        public virtual ICollection<CreatedUrl> CreatedUrls { get; set; } = new List<CreatedUrl>();
    }
} 