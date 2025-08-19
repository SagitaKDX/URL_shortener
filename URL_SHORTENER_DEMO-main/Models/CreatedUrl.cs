using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace shortenerURL_vibing.Models
{
    /*
     * CreatedUrl model represents URLs saved by registered users
     * Links to ShortUrl for the actual URL data and User for ownership
     * Allows users to save and organize their shortened URLs
     * Supports soft delete with IsActive flag
     */
    public class CreatedUrl
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        [Display(Name = "User ID")]
        public Guid UserId { get; set; }

        [Required]
        [Display(Name = "Short URL ID")]
        public Guid ShortUrlId { get; set; }

        [StringLength(100, ErrorMessage = "Title cannot exceed 100 characters")]
        [Display(Name = "Title")]
        public string? Title { get; set; }

        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
        [Display(Name = "Notes")]
        public string? Notes { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Created Date")]
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;

        [ForeignKey("ShortUrlId")]
        public virtual ShortUrl ShortUrl { get; set; } = null!;
    }
}
