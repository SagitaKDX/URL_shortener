using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace shortenerURL_vibing.Models
{
    /*
     * UrlModel represents shortened URLs in the system
     * Contains URL information, analytics, and user association
     * Links to User model to track URL ownership
     * Supports custom aliases and click tracking
     */
    public class UrlModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Original URL is required")]
        [Url(ErrorMessage = "Please enter a valid URL")]
        [Display(Name = "Original URL")]
        public string OriginalUrl { get; set; } = string.Empty;

        [Display(Name = "Shortened URL")]
        public string ShortenedUrl { get; set; } = string.Empty;

        [Display(Name = "Created Date")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Click Count")]
        public int ClickCount { get; set; } = 0;

        [Display(Name = "Custom Alias")]
        public string? CustomAlias { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        // Foreign key to User (nullable for anonymous URLs)
        [Display(Name = "Created By User")]
        public Guid? UserId { get; set; }

        // Navigation property to User
        [ForeignKey("UserId")]
        public virtual User? User { get; set; }
    }
}
