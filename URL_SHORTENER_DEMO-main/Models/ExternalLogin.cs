using System.ComponentModel.DataAnnotations;

namespace shortenerURL_vibing.Models
{
    public class ExternalLogin
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string LoginProvider { get; set; } = string.Empty;
        public string ProviderKey { get; set; } = string.Empty;
        public string? ProviderDisplayName { get; set; }
        public DateTime CreatedAt { get; set; }
        
        // Navigation property
        public User User { get; set; } = null!;
    }
}
