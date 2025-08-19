using shortenerURL_vibing.Models;

namespace shortenerURL_vibing.Services
{
    /*
     * IShortUrlService interface defines URL shortening operations
     * Handles both anonymous and registered user URL management
     * Supports URL sharing, custom aliases, and usage tracking
     * Manages the dual system of ShortUrl (global) and CreatedUrl (user-specific)
     */
    public interface IShortUrlService
    {
        // Core URL operations
        Task<CreateUrlResult> CreateShortUrlAsync(string originalUrl, Guid? userId = null, string? customAlias = null, string? title = null, string? notes = null);
        Task<string?> GetOriginalUrlAsync(string code);

        // Anonymous URL operations (for non-registered users)
        Task<ShortUrl> GenerateShortUrlAsync(string originalUrl, string? customAlias = null);
        Task<ShortUrl?> GetShortUrlByCodeAsync(string code);
        Task<bool> IncrementUsageCountAsync(string code);

        // Registered user operations
        Task<CreatedUrl> SaveUrlForUserAsync(Guid userId, Guid shortUrlId, string? title = null, string? notes = null);
        Task<CreatedUrl?> GetCreatedUrlByIdAsync(Guid id);
        Task<CreatedUrl?> GetUserCreatedUrlAsync(Guid userId, Guid shortUrlId);
        Task<UserUrlsResult> GetUserUrlsAsync(Guid userId, string searchTerm = "", string sortBy = "CreatedDate", string sortDirection = "desc", int page = 1, int pageSize = 10);
        Task<bool> DeleteCreatedUrlAsync(Guid createdUrlId, Guid userId);
        Task<bool> UpdateCreatedUrlAsync(Guid createdUrlId, Guid userId, string? title, string? notes);

        // Analytics
        Task<UrlAnalyticsResult> GetUrlAnalyticsAsync(Guid shortUrlId);

        // URL lookup and sharing
        Task<ShortUrl?> FindExistingUrlAsync(string originalUrl);
        Task<string> NormalizeUrlAsync(string originalUrl);
        
        // Analytics and management
        Task<int> GetTotalUrlCountAsync();
        Task<int> GetTotalUsageCountAsync();
        Task<IEnumerable<ShortUrl>> GetTopUrlsAsync(int count = 10);
        Task<IEnumerable<ShortUrl>> GetRecentUrlsAsync(int count = 10);
        Task<IEnumerable<ShortUrl>> GetRecentRegisteredUserUrlsAsync(int count = 10);
        
        // Admin management
        Task<AdminShortUrlResult> GetShortUrlsForAdminAsync(string searchTerm = "", string sortBy = "UsageCount", string sortDirection = "desc", int page = 1, int pageSize = 15);

        // URL validation and generation
        Task<bool> IsCustomAliasAvailableAsync(string alias);
        Task<string> GenerateUniqueCodeAsync();
        Task<bool> IsValidUrlAsync(string url);
    }

    // Result models for service methods
    public class CreateUrlResult
    {
        public ShortUrl ShortUrl { get; set; } = null!;
        public CreatedUrl? CreatedUrl { get; set; }
        public bool IsExisting { get; set; }
    }

    public class UserUrlsResult
    {
        public List<CreatedUrl> CreatedUrls { get; set; } = new List<CreatedUrl>();
        public int TotalCount { get; set; }
    }

    public class UrlAnalyticsResult
    {
        public ShortUrl ShortUrl { get; set; } = null!;
        public int TotalUsage { get; set; }
        public DateTime CreatedDate { get; set; }
        public List<CreatedUrl> SavedByUsers { get; set; } = new List<CreatedUrl>();
    }

    public class AdminShortUrlResult
    {
        public List<ShortUrlWithSaveInfo> ShortUrls { get; set; } = new List<ShortUrlWithSaveInfo>();
        public int TotalCount { get; set; }
    }

    public class ShortUrlWithSaveInfo
    {
        public ShortUrl ShortUrl { get; set; } = null!;
        public List<CreatedUrl> SavedBy { get; set; } = new List<CreatedUrl>();
        public int TotalSaves { get; set; }
    }
}
