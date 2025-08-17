using System.ComponentModel.DataAnnotations;

namespace shortenerURL_vibing.Models
{
    /*
     * Role model represents different user roles in the system
     * Contains role information and permissions
     * Uses GUID as primary key for consistency with User model
     * Supports different method types for role-based access control
     */
    public class Role
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required(ErrorMessage = "Role name is required")]
        [StringLength(50, ErrorMessage = "Role name cannot exceed 50 characters")]
        [Display(Name = "Role Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Method type cannot exceed 100 characters")]
        [Display(Name = "Method Type")]
        public string? MethodType { get; set; }

        // Navigation property for user roles (many-to-many relationship)
        public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    }
} 