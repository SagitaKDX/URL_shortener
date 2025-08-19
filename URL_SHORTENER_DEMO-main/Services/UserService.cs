using Microsoft.EntityFrameworkCore;
using shortenerURL_vibing.Data;
using shortenerURL_vibing.Models;
using System.Security.Cryptography;
using System.Text;

namespace shortenerURL_vibing.Services
{
    /*
     * UserService implementation providing comprehensive user management functionality
     * Handles user authentication, registration, role assignment, and password security
     * Uses Entity Framework for data persistence and BCrypt for password hashing
     * Implements email confirmation and user activation/deactivation features
     */
    public class UserService : IUserService
    {
        private readonly UrlDbContext _context;
        private readonly IEmailService _emailService;
        private readonly ILogger<UserService> _logger;

        public UserService(UrlDbContext context, IEmailService emailService, ILogger<UserService> logger)
        {
            _context = context;
            _emailService = emailService;
            _logger = logger;
        }

        // User CRUD operations
        public async Task<IEnumerable<User>> GetAllUsersAsync()
        {
            return await _context.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .ToListAsync();
        }

        public async Task<User?> GetUserByIdAsync(Guid id)
        {
            return await _context.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            return await _context.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
        }

        public async Task<User> CreateUserAsync(User user)
        {
            user.Id = Guid.NewGuid();
            user.CreatedAt = DateTime.UtcNow;
            user.Email = user.Email.ToLower();
            
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        public async Task<User?> UpdateUserAsync(User user)
        {
            var existingUser = await _context.Users.FindAsync(user.Id);
            if (existingUser == null) return null;

            existingUser.Email = user.Email.ToLower();
            existingUser.DisplayName = user.DisplayName;
            existingUser.IsActive = user.IsActive;
            existingUser.EmailConfirmed = user.EmailConfirmed;

            await _context.SaveChangesAsync();
            return existingUser;
        }

        public async Task<bool> DeleteUserAsync(Guid id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return false;

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return true;
        }

        // Authentication operations
        public async Task<User?> AuthenticateUserAsync(string email, string password)
        {
            var user = await GetUserByEmailAsync(email);
            if (user == null || !user.IsActive || !user.EmailConfirmed)
                return null;

            var isValidPassword = await VerifyPasswordAsync(password, user.PasswordHash);
            return isValidPassword ? user : null;
        }

        public async Task<string> HashPasswordAsync(string password)
        {
            return await Task.Run(() => BCrypt.Net.BCrypt.HashPassword(password, 12));
        }

        public async Task<bool> VerifyPasswordAsync(string password, string hash)
        {
            return await Task.Run(() => BCrypt.Net.BCrypt.Verify(password, hash));
        }

        // Email confirmation
        public async Task<bool> ConfirmEmailAsync(Guid userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return false;

            user.EmailConfirmed = true;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> IsEmailConfirmedAsync(Guid userId)
        {
            var user = await _context.Users.FindAsync(userId);
            return user?.EmailConfirmed ?? false;
        }

        // User activation/deactivation
        public async Task<bool> ActivateUserAsync(Guid userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return false;

            user.IsActive = true;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeactivateUserAsync(Guid userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return false;

            user.IsActive = false;
            await _context.SaveChangesAsync();
            return true;
        }

        // Role management
        public async Task<IEnumerable<Role>> GetUserRolesAsync(Guid userId)
        {
            return await _context.UserRoles
                .Where(ur => ur.UserId == userId)
                .Select(ur => ur.Role)
                .ToListAsync();
        }

        public async Task<bool> AssignRoleToUserAsync(Guid userId, Guid roleId, string? methodType = null)
        {
            var existingUserRole = await _context.UserRoles
                .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == roleId);

            if (existingUserRole != null) return false; // Already assigned

            var userRole = new UserRole
            {
                UserId = userId,
                RoleId = roleId,
                MethodType = methodType
            };

            _context.UserRoles.Add(userRole);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemoveRoleFromUserAsync(Guid userId, Guid roleId)
        {
            var userRole = await _context.UserRoles
                .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == roleId);

            if (userRole == null) return false;

            _context.UserRoles.Remove(userRole);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> HasRoleAsync(Guid userId, string roleName)
        {
            return await _context.UserRoles
                .AnyAsync(ur => ur.UserId == userId && ur.Role.Name == roleName);
        }

        // Role CRUD operations
        public async Task<IEnumerable<Role>> GetAllRolesAsync()
        {
            return await _context.Roles.ToListAsync();
        }

        public async Task<Role?> GetRoleByIdAsync(Guid id)
        {
            return await _context.Roles.FindAsync(id);
        }

        public async Task<Role?> GetRoleByNameAsync(string name)
        {
            return await _context.Roles
                .FirstOrDefaultAsync(r => r.Name.ToLower() == name.ToLower());
        }

        public async Task<Role> CreateRoleAsync(Role role)
        {
            role.Id = Guid.NewGuid();
            _context.Roles.Add(role);
            await _context.SaveChangesAsync();
            return role;
        }

        public async Task<Role?> UpdateRoleAsync(Role role)
        {
            var existingRole = await _context.Roles.FindAsync(role.Id);
            if (existingRole == null) return null;

            existingRole.Name = role.Name;
            existingRole.MethodType = role.MethodType;

            await _context.SaveChangesAsync();
            return existingRole;
        }

        public async Task<bool> DeleteRoleAsync(Guid id)
        {
            var role = await _context.Roles.FindAsync(id);
            if (role == null) return false;

            _context.Roles.Remove(role);
            await _context.SaveChangesAsync();
            return true;
        }

        // Validation
        public async Task<bool> IsEmailUniqueAsync(string email)
        {
            return !await _context.Users
                .AnyAsync(u => u.Email.ToLower() == email.ToLower());
        }

        public async Task<bool> IsEmailUniqueAsync(string email, Guid excludeUserId)
        {
            return !await _context.Users
                .AnyAsync(u => u.Email.ToLower() == email.ToLower() && u.Id != excludeUserId);
        }

        // Email verification token management
        public async Task<EmailVerificationToken> CreateVerificationTokenAsync(Guid userId)
        {
            // Invalidate any existing tokens for this user
            var existingTokens = await _context.EmailVerificationTokens
                .Where(t => t.UserId == userId && !t.Used)
                .ToListAsync();

            foreach (var token in existingTokens)
            {
                token.Used = true;
            }

            // Generate a new secure token
            var tokenBytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(tokenBytes);
            }
            var tokenString = Convert.ToBase64String(tokenBytes).Replace("+", "-").Replace("/", "_").Replace("=", "");

            var verificationToken = new EmailVerificationToken
            {
                UserId = userId,
                Token = tokenString,
                SentAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddHours(24),
                Used = false,
                MethodType = "EmailVerification"
            };

            _context.EmailVerificationTokens.Add(verificationToken);
            await _context.SaveChangesAsync();

            return verificationToken;
        }

        public async Task<bool> VerifyEmailTokenAsync(string token)
        {
            var verificationToken = await GetVerificationTokenAsync(token);
            if (verificationToken == null || !await IsTokenValidAsync(token))
            {
                return false;
            }

            // Mark token as used
            verificationToken.Used = true;

            // Confirm user's email
            var user = await _context.Users.FindAsync(verificationToken.UserId);
            if (user != null)
            {
                user.EmailConfirmed = true;
            }

            await _context.SaveChangesAsync();

            // Send welcome email
            if (user != null)
            {
                var welcomeBody = _emailService.GenerateWelcomeEmailTemplate(user.DisplayName ?? user.Email.Split('@')[0]);
                await _emailService.SendEmailAsync(user.Email, "Welcome to URL Shortener!", welcomeBody, true);
            }

            return true;
        }

        public async Task<bool> IsTokenValidAsync(string token)
        {
            var verificationToken = await GetVerificationTokenAsync(token);
            if (verificationToken == null)
                return false;

            return !verificationToken.Used && verificationToken.ExpiresAt > DateTime.UtcNow;
        }

        public async Task<EmailVerificationToken?> GetVerificationTokenAsync(string token)
        {
            return await _context.EmailVerificationTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Token == token);
        }

        public async Task<bool> ResendVerificationEmailAsync(Guid userId, string baseUrl)
        {
            var user = await GetUserByIdAsync(userId);
            if (user == null)
            {
                _logger.LogError("User not found for ID: {UserId}", userId);
                return false;
            }
            
            if (user.EmailConfirmed)
            {
                _logger.LogWarning("User {Email} already has confirmed email", user.Email);
                return false;
            }

            // Check if there's a recent token (within last 5 minutes to prevent spam)
            var recentToken = await _context.EmailVerificationTokens
                .Where(t => t.UserId == userId && !t.Used && t.SentAt > DateTime.UtcNow.AddMinutes(-5))
                .FirstOrDefaultAsync();

            if (recentToken != null)
            {
                _logger.LogWarning("Recent verification token found for user {Email}, preventing spam", user.Email);
                return false; // Prevent spam
            }

            // Create new token and send email
            var token = await CreateVerificationTokenAsync(userId);
            var emailResult = await _emailService.SendVerificationEmailAsync(user.Email, token.Token, baseUrl);
            
            if (!emailResult)
            {
                _logger.LogError("Failed to send verification email to: {Email}", user.Email);
            }
            
            return emailResult;
        }

        public async Task<bool> CleanupExpiredTokensAsync()
        {
            var expiredTokens = await _context.EmailVerificationTokens
                .Where(t => t.ExpiresAt < DateTime.UtcNow)
                .ToListAsync();

            _context.EmailVerificationTokens.RemoveRange(expiredTokens);
            var deletedCount = await _context.SaveChangesAsync();

            return deletedCount > 0;
        }

        // Password reset token management
        public async Task<EmailVerificationToken> CreatePasswordResetTokenAsync(Guid userId)
        {
            // Mark existing password reset tokens as used
            var existingTokens = await _context.EmailVerificationTokens
                .Where(t => t.UserId == userId && t.MethodType == "PasswordReset" && !t.Used)
                .ToListAsync();

            foreach (var token in existingTokens)
            {
                token.Used = true;
            }

            // Generate a new secure token
            var tokenBytes = new byte[64];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(tokenBytes);
            }
            var tokenString = Convert.ToBase64String(tokenBytes)
                .Replace("+", "-")
                .Replace("/", "_")
                .Replace("=", "");

            var resetToken = new EmailVerificationToken
            {
                UserId = userId,
                Token = tokenString,
                SentAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddHours(2), // Password reset tokens expire in 2 hours
                Used = false,
                MethodType = "PasswordReset"
            };

            _context.EmailVerificationTokens.Add(resetToken);
            await _context.SaveChangesAsync();

            return resetToken;
        }

        public async Task<bool> SendPasswordResetEmailAsync(string email, string baseUrl)
        {
            try
            {
                var user = await GetUserByEmailAsync(email);
                if (user == null)
                {
                    // Don't reveal if email exists or not for security
                    return true;
                }

                // Check for recent password reset requests (5-minute cooldown)
                var recentToken = await _context.EmailVerificationTokens
                    .Where(t => t.UserId == user.Id && 
                               t.MethodType == "PasswordReset" && 
                               !t.Used && 
                               t.SentAt > DateTime.UtcNow.AddMinutes(-5))
                    .FirstOrDefaultAsync();

                if (recentToken != null)
                {
                    _logger.LogWarning("Password reset email blocked due to rate limiting for user {UserId}", user.Id);
                    return false; // Rate limiting
                }

                // Create password reset token
                var resetToken = await CreatePasswordResetTokenAsync(user.Id);

                // Send password reset email
                var resetUrl = $"{baseUrl}/Account/ResetPassword?token={Uri.EscapeDataString(resetToken.Token)}";
                var subject = "Password Reset Request - URL Shortener";
                var body = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;'>
                        <h2 style='color: #333;'>Password Reset Request</h2>
                        <p>Hello {user.DisplayName ?? user.Email},</p>
                        <p>We received a request to reset your password for your URL Shortener account.</p>
                        <p>Click the button below to reset your password:</p>
                        <div style='text-align: center; margin: 30px 0;'>
                            <a href='{resetUrl}' style='background-color: #007bff; color: white; padding: 12px 24px; text-decoration: none; border-radius: 4px; display: inline-block;'>Reset Password</a>
                        </div>
                        <p>Or copy and paste this link into your browser:</p>
                        <p style='word-break: break-all; color: #666;'>{resetUrl}</p>
                        <p style='color: #666; font-size: 14px;'>
                            This password reset link will expire in 2 hours.<br>
                            If you didn't request this password reset, you can safely ignore this email.
                        </p>
                        <hr style='border: none; border-top: 1px solid #eee; margin: 20px 0;'>
                        <p style='color: #999; font-size: 12px;'>
                            This email was sent from URL Shortener at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC
                        </p>
                    </div>";

                return await _emailService.SendEmailAsync(user.Email, subject, body, true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send password reset email to {Email}", email);
                return false;
            }
        }

        public async Task<bool> VerifyPasswordResetTokenAsync(string token, string newPassword)
        {
            try
            {
                var resetToken = await _context.EmailVerificationTokens
                    .Include(t => t.User)
                    .FirstOrDefaultAsync(t => t.Token == token && 
                                             t.MethodType == "PasswordReset" && 
                                             !t.Used && 
                                             t.ExpiresAt > DateTime.UtcNow);

                if (resetToken == null)
                {
                    return false;
                }

                // Update user password
                resetToken.User.PasswordHash = await HashPasswordAsync(newPassword);
                
                // Mark token as used
                resetToken.Used = true;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Password reset successful for user {UserId}", resetToken.UserId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to reset password with token {Token}", token);
                return false;
            }
        }

        public async Task<EmailVerificationToken?> GetPasswordResetTokenAsync(string token)
        {
            return await _context.EmailVerificationTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Token == token && 
                                         t.MethodType == "PasswordReset" && 
                                         !t.Used && 
                                         t.ExpiresAt > DateTime.UtcNow);
        }

        // OAuth operations
        public async Task<User?> GetUserByGoogleOAuthIdAsync(string googleOAuthId)
        {
            return await _context.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.GoogleOAuthId == googleOAuthId);
        }

        public async Task<User> CreateGoogleOAuthUserAsync(string email, string displayName, string googleOAuthId)
        {
            try
            {
                var user = new User
                {
                    Email = email.ToLower(),
                    DisplayName = displayName,
                    GoogleOAuthId = googleOAuthId,
                    IsOAuthUser = true,
                    EmailConfirmed = true, // OAuth emails are pre-verified
                    IsActive = true,
                    PasswordHash = string.Empty // No password for OAuth users
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // Assign default "User" role
                var userRole = await GetRoleByNameAsync("User");
                if (userRole != null)
                {
                    await AssignRoleToUserAsync(user.Id, userRole.Id, "OAuth Registration");
                }

                _logger.LogInformation("Created new Google OAuth user: {Email} with ID: {UserId}", email, user.Id);
                return user;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Google OAuth user for email: {Email}", email);
                throw;
            }
        }

        public async Task<bool> LinkGoogleOAuthToUserAsync(Guid userId, string googleOAuthId)
        {
            try
            {
                var user = await GetUserByIdAsync(userId);
                if (user == null)
                {
                    return false;
                }

                user.GoogleOAuthId = googleOAuthId;
                user.IsOAuthUser = true;
                user.EmailConfirmed = true; // Confirm email when linking OAuth

                await _context.SaveChangesAsync();
                _logger.LogInformation("Linked Google OAuth to user: {UserId}", userId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to link Google OAuth to user: {UserId}", userId);
                return false;
            }
        }
    }
} 