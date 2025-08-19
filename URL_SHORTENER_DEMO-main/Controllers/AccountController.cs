using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using shortenerURL_vibing.Models;
using shortenerURL_vibing.Models.ViewModels;
using shortenerURL_vibing.Services;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace shortenerURL_vibing.Controllers
{
    /*
     * AccountController handles user authentication and registration UI
     * Provides views for login, registration, email verification, and account management
     * Integrates with UserService and EmailService for backend functionality
     * Supports both authenticated and anonymous user experiences
     */
    public class AccountController : Controller
    {
        private readonly IUserService _userService;
        private readonly IEmailService _emailService;
        private readonly ILogger<AccountController> _logger;

        public AccountController(IUserService userService, IEmailService emailService, ILogger<AccountController> logger)
        {
            _userService = userService;
            _emailService = emailService;
            _logger = logger;
        }

        // GET: Account/Login
        public IActionResult Login()
        {
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var user = await _userService.AuthenticateUserAsync(model.Email, model.Password);
                if (user == null)
                {
                    ModelState.AddModelError("", "Invalid email or password.");
                    return View(model);
                }

                if (!user.EmailConfirmed)
                {
                    TempData["UserId"] = user.Id.ToString();
                    return RedirectToAction("EmailSent");
                }

                // Set session data for user authentication
                HttpContext.Session.SetString("UserId", user.Id.ToString());
                HttpContext.Session.SetString("UserEmail", user.Email);
                if (!string.IsNullOrEmpty(user.DisplayName))
                {
                    HttpContext.Session.SetString("UserDisplayName", user.DisplayName);
                }

                TempData["SuccessMessage"] = "Login successful!";
                return RedirectToAction("Index", "Home");
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "An error occurred during login. Please try again.");
                return View(model);
            }
        }

        // GET: Account/Register
        public IActionResult Register()
        {
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // Check if email already exists
                if (!await _userService.IsEmailUniqueAsync(model.Email))
                {
                    ModelState.AddModelError("Email", "An account with this email already exists.");
                    return View(model);
                }

                // Create user
                var user = new User
                {
                    Email = model.Email,
                    DisplayName = model.DisplayName,
                    PasswordHash = await _userService.HashPasswordAsync(model.Password),
                    IsActive = true,
                    EmailConfirmed = false
                };

                var createdUser = await _userService.CreateUserAsync(user);

                // Assign default "User" role
                var userRole = await _userService.GetRoleByNameAsync("User");
                if (userRole != null)
                {
                    await _userService.AssignRoleToUserAsync(createdUser.Id, userRole.Id);
                }

                // Create verification token and send email
                var token = await _userService.CreateVerificationTokenAsync(createdUser.Id);
                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                
                var emailSent = await _userService.ResendVerificationEmailAsync(createdUser.Id, baseUrl);
                
                if (!emailSent)
                {
                    _logger.LogError("Failed to send verification email to {Email}", model.Email);
                }

                TempData["Email"] = createdUser.Email;
                TempData["UserId"] = createdUser.Id.ToString();
                return RedirectToAction("EmailSent");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during registration for {Email}", model.Email);
                ModelState.AddModelError("", "An error occurred during registration. Please try again.");
                return View(model);
            }
        }

        // GET: Account/EmailSent
        public IActionResult EmailSent()
        {
            var email = TempData["Email"]?.ToString();
            var userId = TempData["UserId"]?.ToString();
            
            if (string.IsNullOrEmpty(email) && string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Register");
            }

            var model = new EmailSentViewModel
            {
                Email = email ?? "",
                UserId = !string.IsNullOrEmpty(userId) ? Guid.Parse(userId) : Guid.Empty
            };

            return View(model);
        }

        // POST: Account/ResendVerification
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendVerification(Guid userId)
        {
            try
            {
                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var result = await _userService.ResendVerificationEmailAsync(userId, baseUrl);
                
                if (result)
                {
                    TempData["SuccessMessage"] = "Verification email sent successfully!";
                }
                else
                {
                    TempData["ErrorMessage"] = "Unable to send verification email. Please try again later.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while resending verification email for user ID: {UserId}", userId);
                TempData["ErrorMessage"] = "An error occurred. Please try again.";
            }

            return RedirectToAction("EmailSent", new { userId = userId });
        }

        // GET: Account/VerifyEmail
        public async Task<IActionResult> VerifyEmail(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                return RedirectToAction("VerificationFailed", new { error = "Invalid verification token" });
            }

            try
            {
                var result = await _userService.VerifyEmailTokenAsync(token);
                if (result)
                {
                    return RedirectToAction("EmailVerified");
                }
                else
                {
                    return RedirectToAction("VerificationFailed", new { error = "Invalid or expired verification token" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during email verification with token: {Token}", token);
                return RedirectToAction("VerificationFailed", new { error = "An error occurred during verification" });
            }
        }

        // GET: Account/EmailVerified
        public IActionResult EmailVerified()
        {
            return View();
        }

        // GET: Account/VerificationFailed
        public IActionResult VerificationFailed(string error = "")
        {
            ViewBag.ErrorMessage = error;
            return View();
        }

        // GET: Account/Profile
        public async Task<IActionResult> Profile()
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
            {
                return RedirectToAction("Login");
            }

            var user = await _userService.GetUserByIdAsync(userId);
            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login");
            }

            var model = new ProfileViewModel
            {
                Id = user.Id,
                Email = user.Email,
                DisplayName = user.DisplayName,
                CreatedAt = user.CreatedAt,
                EmailConfirmed = user.EmailConfirmed,
                IsActive = user.IsActive
            };

            return View(model);
        }

        // POST: Account/Profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
            {
                return RedirectToAction("Login");
            }

            if (userId != model.Id)
            {
                return RedirectToAction("Login");
            }

            try
            {
                var user = await _userService.GetUserByIdAsync(userId);
                if (user == null)
                {
                    return RedirectToAction("Login");
                }

                // Update display name
                user.DisplayName = model.DisplayName;
                
                // Handle password change if provided
                if (!string.IsNullOrEmpty(model.CurrentPassword) && !string.IsNullOrEmpty(model.NewPassword))
                {
                    // Verify current password
                    var isCurrentPasswordValid = await _userService.VerifyPasswordAsync(model.CurrentPassword, user.PasswordHash);
                    if (!isCurrentPasswordValid)
                    {
                        ModelState.AddModelError("CurrentPassword", "Current password is incorrect.");
                        return View(model);
                    }

                    // Update password
                    user.PasswordHash = await _userService.HashPasswordAsync(model.NewPassword);
                    TempData["SuccessMessage"] = "Profile and password updated successfully!";
                }
                else
                {
                    TempData["SuccessMessage"] = "Profile updated successfully!";
                }

                await _userService.UpdateUserAsync(user);

                // Update session data if display name changed
                if (!string.IsNullOrEmpty(user.DisplayName))
                {
                    HttpContext.Session.SetString("UserDisplayName", user.DisplayName);
                }

                return RedirectToAction("Profile");
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "An error occurred while updating your profile. Please try again.");
                return View(model);
            }
        }

        // GET: Account/Logout
        public IActionResult Logout()
        {
            // Clear session data
            HttpContext.Session.Clear();
            TempData["SuccessMessage"] = "You have been logged out successfully.";
            return RedirectToAction("Index", "Home");
        }

        // GET: Account/TestEmail - For debugging email configuration
        public async Task<IActionResult> TestEmail(string email = "")
        {
            if (string.IsNullOrEmpty(email))
            {
                ViewBag.Message = "Please provide an email address in the URL: /Account/TestEmail?email=your@email.com";
                return View();
            }

            _logger.LogInformation("Testing email configuration by sending test email to: {Email}", email);

            try
            {
                // Check if email service is configured
                if (!_emailService.IsConfigured())
                {
                    _logger.LogError("Email service is not properly configured");
                    ViewBag.Message = "Email service is not properly configured. Check your appsettings.json file.";
                    ViewBag.IsError = true;
                    return View();
                }

                // Send a test email
                var subject = "Test Email from URL Shortener";
                var body = $@"
                    <h2>Email Configuration Test</h2>
                    <p>This is a test email sent at {DateTime.Now:yyyy-MM-dd HH:mm:ss}</p>
                    <p>If you received this email, your SMTP configuration is working correctly.</p>
                    <p>Best regards,<br>URL Shortener Team</p>
                ";

                var result = await _emailService.SendEmailAsync(email, subject, body, true);

                if (result)
                {
                    _logger.LogInformation("Test email sent successfully to: {Email}", email);
                    ViewBag.Message = $"Test email sent successfully to {email}. Check your inbox!";
                    ViewBag.IsError = false;
                }
                else
                {
                    _logger.LogError("Failed to send test email to: {Email}", email);
                    ViewBag.Message = $"Failed to send test email to {email}. Check the logs for details.";
                    ViewBag.IsError = true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while sending test email to: {Email}", email);
                ViewBag.Message = $"Error sending test email: {ex.Message}";
                ViewBag.IsError = true;
            }

            return View();
        }

        // GET: Account/DebugSignupEmail - For debugging signup email issues  
        public async Task<IActionResult> DebugSignupEmail(string email = "")
        {
            if (string.IsNullOrEmpty(email))
            {
                ViewBag.Message = "Please provide an email address in the URL: /Account/DebugSignupEmail?email=your@email.com";
                return View("TestEmail");
            }

            _logger.LogInformation("Testing signup email flow for: {Email}", email);

            try
            {
                // Find or create a test user
                var existingUser = await _userService.GetUserByEmailAsync(email);
                User testUser;

                if (existingUser == null)
                {
                    _logger.LogInformation("Creating test user for email: {Email}", email);
                    testUser = new User
                    {
                        Email = email,
                        DisplayName = "Test User",
                        PasswordHash = await _userService.HashPasswordAsync("TempPassword123!"),
                        IsActive = true,
                        EmailConfirmed = false
                    };
                    testUser = await _userService.CreateUserAsync(testUser);
                }
                else
                {
                    testUser = existingUser;
                    // Reset email confirmation status for testing
                    testUser.EmailConfirmed = false;
                    await _userService.UpdateUserAsync(testUser);
                }

                _logger.LogInformation("Test user ready. User ID: {UserId}, Email: {Email}", testUser.Id, testUser.Email);

                // Test the verification email sending
                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                _logger.LogInformation("Testing verification email with base URL: {BaseUrl}", baseUrl);

                var result = await _userService.ResendVerificationEmailAsync(testUser.Id, baseUrl);

                if (result)
                {
                    _logger.LogInformation("Signup verification email test successful for: {Email}", email);
                    ViewBag.Message = $"Signup verification email sent successfully to {email}. Check your inbox and the application logs!";
                    ViewBag.IsError = false;
                }
                else
                {
                    _logger.LogError("Signup verification email test failed for: {Email}", email);
                    ViewBag.Message = $"Failed to send signup verification email to {email}. Check the application logs for detailed error information.";
                    ViewBag.IsError = true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception during signup email test for: {Email}", email);
                ViewBag.Message = $"Error during signup email test: {ex.Message}";
                ViewBag.IsError = true;
            }

            return View("TestEmail");
        }

        // GET: Account/CheckAdminStatus - For checking admin role in JavaScript
        [HttpGet]
        public async Task<IActionResult> CheckAdminStatus()
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
            {
                return Json(new { isAdmin = false });
            }

            try
            {
                var isAdmin = await _userService.HasRoleAsync(userId, "Admin");
                return Json(new { isAdmin = isAdmin });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking admin status for user {UserId}", userId);
                return Json(new { isAdmin = false });
            }
        }

        // GET: Account/ForgotPassword
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // POST: Account/ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var result = await _userService.SendPasswordResetEmailAsync(model.Email, baseUrl);

                // Always show success message for security (don't reveal if email exists)
                TempData["Email"] = model.Email;
                return RedirectToAction("ForgotPasswordConfirmation");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during forgot password request for {Email}", model.Email);
                ModelState.AddModelError("", "An error occurred. Please try again later.");
                return View(model);
            }
        }

        // GET: Account/ForgotPasswordConfirmation
        public IActionResult ForgotPasswordConfirmation()
        {
            var email = TempData["Email"]?.ToString();
            ViewBag.Email = email;
            return View();
        }

        // GET: Account/ResetPassword
        public async Task<IActionResult> ResetPassword(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                TempData["ErrorMessage"] = "Invalid password reset link.";
                return RedirectToAction("ForgotPassword");
            }

            try
            {
                var resetToken = await _userService.GetPasswordResetTokenAsync(token);
                if (resetToken == null)
                {
                    TempData["ErrorMessage"] = "Invalid or expired password reset link.";
                    return RedirectToAction("ForgotPassword");
                }

                var model = new ResetPasswordViewModel
                {
                    Token = token,
                    Email = resetToken.User.Email
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while validating password reset token: {Token}", token);
                TempData["ErrorMessage"] = "An error occurred. Please try again.";
                return RedirectToAction("ForgotPassword");
            }
        }

        // POST: Account/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var result = await _userService.VerifyPasswordResetTokenAsync(model.Token, model.Password);
                if (result)
                {
                    TempData["SuccessMessage"] = "Your password has been reset successfully. Please log in with your new password.";
                    return RedirectToAction("Login");
                }
                else
                {
                    ModelState.AddModelError("", "Invalid or expired password reset link.");
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during password reset for token: {Token}", model.Token);
                ModelState.AddModelError("", "An error occurred. Please try again.");
                return View(model);
            }
        }

        // POST: Account/ExternalLogin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ExternalLogin(string provider, string? returnUrl = null)
        {
            var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Account", new { returnUrl });
            var properties = new AuthenticationProperties 
            { 
                RedirectUri = redirectUrl,
                Items = 
                {
                    ["LoginProvider"] = provider
                }
            };

            // Add additional properties for better UX
            if (provider == "Google")
            {
                properties.SetParameter("prompt", "select_account");
                properties.SetParameter("access_type", "online");
            }

            return Challenge(properties, provider);
        }

        // GET: Account/ExternalLoginCallback
        public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
        {
            returnUrl ??= Url.Content("~/");

            if (remoteError != null)
            {
                TempData["ErrorMessage"] = $"Error from external provider: {remoteError}";
                return RedirectToAction("Login");
            }

            var result = await HttpContext.AuthenticateAsync("Google");
            if (result?.Succeeded != true)
            {
                TempData["ErrorMessage"] = "Error loading external login information.";
                return RedirectToAction("Login");
            }

            try
            {
                var email = result.Principal?.FindFirstValue(ClaimTypes.Email);
                var nameIdentifier = result.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var name = result.Principal?.FindFirstValue(ClaimTypes.Name);

                if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(nameIdentifier))
                {
                    TempData["ErrorMessage"] = "Unable to get user information from Google.";
                    return RedirectToAction("Login");
                }

                // Check if user already exists with this Google OAuth ID
                var existingOAuthUser = await _userService.GetUserByGoogleOAuthIdAsync(nameIdentifier);

                if (existingOAuthUser != null)
                {
                    // User exists, sign them in
                    SignInUser(existingOAuthUser);
                    TempData["SuccessMessage"] = $"Welcome back, {existingOAuthUser.DisplayName ?? existingOAuthUser.Email}!";
                    return LocalRedirect(returnUrl);
                }

                // Check if user exists with this email (existing account)
                var userByEmail = await _userService.GetUserByEmailAsync(email);

                if (userByEmail != null)
                {
                    // Link the Google OAuth to existing user
                    await _userService.LinkGoogleOAuthToUserAsync(userByEmail.Id, nameIdentifier);
                    SignInUser(userByEmail);
                    TempData["SuccessMessage"] = $"Google account linked successfully! Welcome back, {userByEmail.DisplayName ?? userByEmail.Email}!";
                    return LocalRedirect(returnUrl);
                }

                // Create new user with Google OAuth
                var newUser = await _userService.CreateGoogleOAuthUserAsync(
                    email,
                    name ?? email.Split('@')[0],
                    nameIdentifier);

                SignInUser(newUser);
                TempData["SuccessMessage"] = $"Account created successfully using Google! Welcome, {newUser.DisplayName}!";
                return LocalRedirect(returnUrl);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during Google OAuth callback");
                TempData["ErrorMessage"] = "An error occurred during login. Please try again.";
                return RedirectToAction("Login");
            }
        }

        private void SignInUser(User user)
        {
            HttpContext.Session.SetString("UserId", user.Id.ToString());
            HttpContext.Session.SetString("UserEmail", user.Email);
            if (!string.IsNullOrEmpty(user.DisplayName))
            {
                HttpContext.Session.SetString("UserDisplayName", user.DisplayName);
            }
        }
    }


} 