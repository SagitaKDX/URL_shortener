using shortenerURL_vibing.Models;

namespace shortenerURL_vibing.Models.ViewModels
{
    public class HomeViewModel
    {
        public List<ShortUrl> TopPerformingUrls { get; set; } = new List<ShortUrl>();
    }
}
