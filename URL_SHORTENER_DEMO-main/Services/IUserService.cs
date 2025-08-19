using shortenerURL_vibing.Models;

namespace shortenerURL_vibing.Services
{
    /*
     * Interface defining user management operations
     * Includes authentication, registration, role management, and user CRUD operations
     * Supports email confirmation and password management
     * Provides methods for role assignment and user activation/deactivation
     */
    public interface IUserService
    {
        // User CRUD operations
        Task<IEnumerable<User>> GetAllUsersAsync();
        Task<User?> GetUserByIdAsync(Guid id);
        Task<User?> GetUserByEmailAsync(string email);
        Task<User> CreateUserAsync(User user);
        Task<User?> UpdateUserAsync(User user);
        Task<bool> DeleteUserAsync(Guid id);

        // Authentication operations
        Task<User?> AuthenticateUserAsync(string email, string password);
        Task<string> HashPasswordAsync(string password);
        Task<bool> VerifyPasswordAsync(string password, string hash);

        // Email confirmation
        Task<bool> ConfirmEmailAsync(Guid userId);
        Task<bool> IsEmailConfirmedAsync(Guid userId);

        // User activation/deactivation
        Task<bool> ActivateUserAsync(Guid userId);
        Task<bool> DeactivateUserAsync(Guid userId);

        // Role management
        Task<IEnumerable<Role>> GetUserRolesAsync(Guid userId);
        Task<bool> AssignRoleToUserAsync(Guid userId, Guid roleId, string? methodType = null);
        Task<bool> RemoveRoleFromUserAsync(Guid userId, Guid roleId);
        Task<bool> HasRoleAsync(Guid userId, string roleName);

        // Role CRUD operations
        Task<IEnumerable<Role>> GetAllRolesAsync();
        Task<Role?> GetRoleByIdAsync(Guid id);
        Task<Role?> GetRoleByNameAsync(string name);
        Task<Role> CreateRoleAsync(Role role);
        Task<Role?> UpdateRoleAsync(Role role);
        Task<bool> DeleteRoleAsync(Guid id);

        // Email verification token management
        Task<EmailVerificationToken> CreateVerificationTokenAsync(Guid userId);
        Task<bool> VerifyEmailTokenAsync(string token);
        Task<bool> IsTokenValidAsync(string token);
        Task<EmailVerificationToken?> GetVerificationTokenAsync(string token);
        Task<bool> ResendVerificationEmailAsync(Guid userId, string baseUrl);
        Task<bool> CleanupExpiredTokensAsync();

        // Password reset token management
        Task<EmailVerificationToken> CreatePasswordResetTokenAsync(Guid userId);
        Task<bool> SendPasswordResetEmailAsync(string email, string baseUrl);
        Task<bool> VerifyPasswordResetTokenAsync(string token, string newPassword);
        Task<EmailVerificationToken?> GetPasswordResetTokenAsync(string token);

        // Validation
        Task<bool> IsEmailUniqueAsync(string email);
        Task<bool> IsEmailUniqueAsync(string email, Guid excludeUserId);

        // OAuth operations
        Task<User?> GetUserByGoogleOAuthIdAsync(string googleOAuthId);
        Task<User> CreateGoogleOAuthUserAsync(string email, string displayName, string googleOAuthId);
        Task<bool> LinkGoogleOAuthToUserAsync(Guid userId, string googleOAuthId);
    }
} 