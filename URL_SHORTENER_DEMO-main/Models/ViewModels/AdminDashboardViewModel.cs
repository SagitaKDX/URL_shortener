using shortenerURL_vibing.Models;
using shortenerURL_vibing.Services;

namespace shortenerURL_vibing.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalUrls { get; set; }
        public int TotalClicks { get; set; }
        public int ActiveUsers { get; set; }
        public int RecentUsers { get; set; } // Users registered in last 7 days
        public int RecentUrls { get; set; } // URLs created in last 7 days
        
        public List<User> RecentUserRegistrations { get; set; } = new List<User>();
        public List<UrlModel> RecentUrlsCreated { get; set; } = new List<UrlModel>();
        public List<ShortUrl> TopUrls { get; set; } = new List<ShortUrl>(); // Most used URLs from ShortUrl table
    }
}
