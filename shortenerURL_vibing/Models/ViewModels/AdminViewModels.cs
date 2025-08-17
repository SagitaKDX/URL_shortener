using shortenerURL_vibing.Models;
using System.ComponentModel.DataAnnotations;

namespace shortenerURL_vibing.Models.ViewModels
{
    public class AdminUserManagementViewModel
    {
        public List<UserWithRolesViewModel> Users { get; set; } = new List<UserWithRolesViewModel>();
        public List<Role> AvailableRoles { get; set; } = new List<Role>();
        public int TotalUsers { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public string SearchTerm { get; set; } = string.Empty;
        public string SortBy { get; set; } = "CreatedAt";
        public string SortDirection { get; set; } = "desc";
    }

    public class UserWithRolesViewModel
    {
        public User User { get; set; } = null!;
        public List<Role> Roles { get; set; } = new List<Role>();
        public int UrlCount { get; set; }
        public int TotalClicks { get; set; }
    }

    public class EditUserViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Display name cannot exceed 100 characters")]
        [Display(Name = "Display Name")]
        public string? DisplayName { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; }

        [Display(Name = "Email Confirmed")]
        public bool EmailConfirmed { get; set; }

        [Display(Name = "Assigned Roles")]
        public List<Guid> SelectedRoleIds { get; set; } = new List<Guid>();

        public List<Role> AvailableRoles { get; set; } = new List<Role>();
        public List<Role> CurrentRoles { get; set; } = new List<Role>();
    }

    public class AdminUrlManagementViewModel
    {
        public List<UrlWithUserViewModel> Urls { get; set; } = new List<UrlWithUserViewModel>();
        public int TotalUrls { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public string SearchTerm { get; set; } = string.Empty;
        public string SortBy { get; set; } = "UsageCount";
        public string SortDirection { get; set; } = "desc";
    }

    public class UrlWithUserViewModel
    {
        public UrlModel Url { get; set; } = null!;
        public User? User { get; set; }
    }

    // New view models for ShortUrl system
    public class AdminShortUrlManagementViewModel
    {
        public List<ShortUrlWithUsersViewModel> ShortUrls { get; set; } = new List<ShortUrlWithUsersViewModel>();
        public int TotalUrls { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public string SearchTerm { get; set; } = string.Empty;
        public string SortBy { get; set; } = "UsageCount";
        public string SortDirection { get; set; } = "desc";
    }

    public class ShortUrlWithUsersViewModel
    {
        public ShortUrl ShortUrl { get; set; } = null!;
        public List<User> SavedByUsers { get; set; } = new List<User>();
        public int TotalSaves { get; set; }
    }
}
