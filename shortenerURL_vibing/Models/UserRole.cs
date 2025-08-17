using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace shortenerURL_vibing.Models
{
    /*
     * UserRole model represents the many-to-many relationship between User and Role entities
     * Acts as a junction table for the User-Role relationship
     * Contains foreign keys to both User and Role entities
     * Supports additional metadata like method type for specific role assignments
     */
    public class UserRole
    {
        [Required]
        [Display(Name = "User ID")]
        public Guid UserId { get; set; }

        [Required]
        [Display(Name = "Role ID")]
        public Guid RoleId { get; set; }

        [StringLength(100, ErrorMessage = "Method type cannot exceed 100 characters")]
        [Display(Name = "Method Type")]
        public string? MethodType { get; set; }

        // Navigation properties
        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;

        [ForeignKey("RoleId")]
        public virtual Role Role { get; set; } = null!;
    }
} 