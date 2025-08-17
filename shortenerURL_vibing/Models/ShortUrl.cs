using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace shortenerURL_vibing.Models
{
    /*
     * ShortUrl model represents the global short URL registry
     * Contains all shortened URLs accessible to both registered and non-registered users
     * Tracks usage count when URLs are regenerated/requested
     * First-created URLs are stored here for sharing across all users
     */
    public class ShortUrl
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required(ErrorMessage = "Short code is required")]
        [StringLength(100, ErrorMessage = "Short code cannot exceed 100 characters")]
        [Display(Name = "Short Code")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Original URL is required")]
        [Url(ErrorMessage = "Please enter a valid URL")]
        [StringLength(2000, ErrorMessage = "URL cannot exceed 2000 characters")]
        [Display(Name = "Original URL")]
        public string OriginalUrl { get; set; } = string.Empty;

        [Required(ErrorMessage = "Normalized URL is required")]
        [StringLength(2000, ErrorMessage = "Normalized URL cannot exceed 2000 characters")]
        [Display(Name = "Normalized URL")]
        public string NormalizeUrl { get; set; } = string.Empty;

        [Display(Name = "Usage Count")]
        public int UsageCount { get; set; } = 0;

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Created Date")]
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        // Navigation property for saved URLs
        public virtual ICollection<CreatedUrl> CreatedUrls { get; set; } = new List<CreatedUrl>();
    }
}
