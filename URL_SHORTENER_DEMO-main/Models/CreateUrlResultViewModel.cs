using shortenerURL_vibing.Services;

namespace shortenerURL_vibing.Models
{
    public class CreateUrlResultViewModel
    {
        public string OriginalUrl { get; set; } = string.Empty;
        public string ShortenedUrl { get; set; } = string.Empty;
        public string ShortCode { get; set; } = string.Empty;
        public bool IsUserRegistered { get; set; }
        public bool IsExistingUrl { get; set; }
        public ShortUrl ShortUrl { get; set; } = null!;
    }
}
