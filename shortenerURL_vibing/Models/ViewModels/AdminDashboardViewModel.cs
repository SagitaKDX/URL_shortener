using shortenerURL_vibing.Models;

namespace shortenerURL_vibing.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalUrls { get; set; }
        public int TotalShortUrls { get; set; }
        public int TotalClicks { get; set; }
        public int TotalUsage { get; set; } // Total usage count from ShortUrls
        public int ActiveUsers { get; set; }
        public int RecentUsers { get; set; } // Users registered in last 7 days
        public int RecentUrls { get; set; } // URLs created in last 7 days
        public int RecentShortUrls { get; set; } // Short URLs created in last 7 days
        
        public List<User> RecentUserRegistrations { get; set; } = new List<User>();
        public List<UrlModel> RecentUrlsCreated { get; set; } = new List<UrlModel>();
        public List<ShortUrl> RecentShortUrlsCreated { get; set; } = new List<ShortUrl>();
        public List<UrlModel> TopUrls { get; set; } = new List<UrlModel>(); // Most clicked URLs (legacy)
        public List<ShortUrl> TopShortUrls { get; set; } = new List<ShortUrl>(); // Top performing URLs by usage count
    }
}
