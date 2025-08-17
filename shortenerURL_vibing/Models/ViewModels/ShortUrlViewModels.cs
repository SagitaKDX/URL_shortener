using shortenerURL_vibing.Models;
using System.ComponentModel.DataAnnotations;

namespace shortenerURL_vibing.Models.ViewModels
{
    public class CreateShortUrlViewModel
    {
        [Required(ErrorMessage = "Original URL is required")]
        [Url(ErrorMessage = "Please enter a valid URL")]
        [Display(Name = "Original URL")]
        public string OriginalUrl { get; set; } = string.Empty;

        [Display(Name = "Save to My URLs")]
        public bool SaveToAccount { get; set; } = true;

        [StringLength(100, ErrorMessage = "Title cannot exceed 100 characters")]
        [Display(Name = "Title (Optional)")]
        public string? Title { get; set; }

        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
        [Display(Name = "Notes (Optional)")]
        public string? Notes { get; set; }
    }

    public class ShortUrlResultViewModel
    {
        public ShortUrl ShortUrl { get; set; } = null!;
        public string FullShortUrl { get; set; } = string.Empty;
        public bool IsExisting { get; set; }
        public bool IsSaved { get; set; }
        public CreatedUrl? CreatedUrl { get; set; }
    }

    public class UserUrlsViewModel
    {
        public List<CreatedUrlViewModel> CreatedUrls { get; set; } = new List<CreatedUrlViewModel>();
        public int TotalUrls { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public string SearchTerm { get; set; } = string.Empty;
        public string SortBy { get; set; } = "CreatedDate";
        public string SortDirection { get; set; } = "desc";
    }

    public class CreatedUrlViewModel
    {
        public CreatedUrl CreatedUrl { get; set; } = null!;
        public ShortUrl ShortUrl { get; set; } = null!;
        public string FullShortUrl { get; set; } = string.Empty;
    }

    public class EditCreatedUrlViewModel
    {
        public Guid Id { get; set; }
        public Guid ShortUrlId { get; set; }
        public string OriginalUrl { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Title cannot exceed 100 characters")]
        [Display(Name = "Title")]
        public string? Title { get; set; }

        [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
        [Display(Name = "Notes")]
        public string? Notes { get; set; }
    }

    public class UrlAnalyticsViewModel
    {
        public ShortUrl ShortUrl { get; set; } = null!;
        public string FullShortUrl { get; set; } = string.Empty;
        public int TotalUsage { get; set; }
        public DateTime CreatedDate { get; set; }
        public List<CreatedUrl> SavedByUsers { get; set; } = new List<CreatedUrl>();
    }

    public class CreateShortUrlAjaxRequest
    {
        public string OriginalUrl { get; set; } = string.Empty;
        public bool SaveToAccount { get; set; } = false;
        public string? Title { get; set; }
        public string? Notes { get; set; }
    }
}
