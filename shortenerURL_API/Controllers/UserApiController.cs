using Microsoft.AspNetCore.Mvc;
using shortenerURL_vibing.Models;
using shortenerURL_vibing.Services;

namespace shortenerURL_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserApiController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserApiController(IUserService userService)
        {
            _userService = userService;
        }

        /*
         * User authentication and registration endpoints
         * Handles login, registration, email confirmation, and password management
         * Returns appropriate HTTP status codes and error messages
         * Implements security best practices for authentication
         */

        // POST: api/UserApi/register
        [HttpPost("register")]
        public async Task<ActionResult<User>> Register([FromBody] RegisterRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Check if email is unique
                if (!await _userService.IsEmailUniqueAsync(request.Email))
                {
                    return BadRequest(new { error = "Email already exists" });
                }

                // Create user
                var user = new User
                {
                    Email = request.Email,
                    DisplayName = request.DisplayName,
                    PasswordHash = await _userService.HashPasswordAsync(request.Password),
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
                await _userService.ResendVerificationEmailAsync(createdUser.Id, baseUrl);

                // Remove sensitive information
                createdUser.PasswordHash = "";

                return CreatedAtAction(nameof(GetUser), new { id = createdUser.Id }, new 
                { 
                    user = createdUser, 
                    message = "Registration successful. Please check your email to verify your account." 
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // POST: api/UserApi/login
        [HttpPost("login")]
        public async Task<ActionResult<object>> Login([FromBody] LoginRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var user = await _userService.AuthenticateUserAsync(request.Email, request.Password);
                if (user == null)
                {
                    return Unauthorized(new { error = "Invalid email or password" });
                }

                var roles = await _userService.GetUserRolesAsync(user.Id);

                return Ok(new
                {
                    user = new
                    {
                        id = user.Id,
                        email = user.Email,
                        displayName = user.DisplayName,
                        isActive = user.IsActive,
                        emailConfirmed = user.EmailConfirmed,
                        createdAt = user.CreatedAt
                    },
                    roles = roles.Select(r => new { id = r.Id, name = r.Name, methodType = r.MethodType })
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // GET: api/UserApi
        [HttpGet]
        public async Task<ActionResult<IEnumerable<User>>> GetUsers()
        {
            try
            {
                var users = await _userService.GetAllUsersAsync();
                // Remove sensitive information
                foreach (var user in users)
                {
                    user.PasswordHash = "";
                }
                return Ok(users);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // GET: api/UserApi/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<User>> GetUser(Guid id)
        {
            try
            {
                var user = await _userService.GetUserByIdAsync(id);
                if (user == null)
                {
                    return NotFound(new { error = "User not found" });
                }

                // Remove sensitive information
                user.PasswordHash = "";
                return Ok(user);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // PUT: api/UserApi/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(Guid id, [FromBody] User user)
        {
            try
            {
                if (id != user.Id)
                {
                    return BadRequest(new { error = "ID mismatch" });
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Check if email is unique (excluding current user)
                if (!await _userService.IsEmailUniqueAsync(user.Email, id))
                {
                    return BadRequest(new { error = "Email already exists" });
                }

                var updatedUser = await _userService.UpdateUserAsync(user);
                if (updatedUser == null)
                {
                    return NotFound(new { error = "User not found" });
                }

                // Remove sensitive information
                updatedUser.PasswordHash = "";
                return Ok(updatedUser);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // DELETE: api/UserApi/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            try
            {
                var result = await _userService.DeleteUserAsync(id);
                if (!result)
                {
                    return NotFound(new { error = "User not found" });
                }

                return Ok(new { message = "User deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // POST: api/UserApi/{id}/confirm-email
        [HttpPost("{id}/confirm-email")]
        public async Task<IActionResult> ConfirmEmail(Guid id)
        {
            try
            {
                var result = await _userService.ConfirmEmailAsync(id);
                if (!result)
                {
                    return NotFound(new { error = "User not found" });
                }

                return Ok(new { message = "Email confirmed successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // POST: api/UserApi/{id}/activate
        [HttpPost("{id}/activate")]
        public async Task<IActionResult> ActivateUser(Guid id)
        {
            try
            {
                var result = await _userService.ActivateUserAsync(id);
                if (!result)
                {
                    return NotFound(new { error = "User not found" });
                }

                return Ok(new { message = "User activated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // POST: api/UserApi/{id}/deactivate
        [HttpPost("{id}/deactivate")]
        public async Task<IActionResult> DeactivateUser(Guid id)
        {
            try
            {
                var result = await _userService.DeactivateUserAsync(id);
                if (!result)
                {
                    return NotFound(new { error = "User not found" });
                }

                return Ok(new { message = "User deactivated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // GET: api/UserApi/{id}/roles
        [HttpGet("{id}/roles")]
        public async Task<ActionResult<IEnumerable<Role>>> GetUserRoles(Guid id)
        {
            try
            {
                var roles = await _userService.GetUserRolesAsync(id);
                return Ok(roles);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // POST: api/UserApi/{userId}/roles/{roleId}
        [HttpPost("{userId}/roles/{roleId}")]
        public async Task<IActionResult> AssignRole(Guid userId, Guid roleId, [FromBody] AssignRoleRequest? request = null)
        {
            try
            {
                var result = await _userService.AssignRoleToUserAsync(userId, roleId, request?.MethodType);
                if (!result)
                {
                    return BadRequest(new { error = "Role already assigned or user/role not found" });
                }

                return Ok(new { message = "Role assigned successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // DELETE: api/UserApi/{userId}/roles/{roleId}
        [HttpDelete("{userId}/roles/{roleId}")]
        public async Task<IActionResult> RemoveRole(Guid userId, Guid roleId)
        {
            try
            {
                var result = await _userService.RemoveRoleFromUserAsync(userId, roleId);
                if (!result)
                {
                    return NotFound(new { error = "Role assignment not found" });
                }

                return Ok(new { message = "Role removed successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // GET: api/UserApi/verify-email
        [HttpGet("verify-email")]
        public async Task<IActionResult> VerifyEmail([FromQuery] string token)
        {
            try
            {
                if (string.IsNullOrEmpty(token))
                {
                    return Redirect($"/Account/VerificationFailed?error=Token is required");
                }

                var result = await _userService.VerifyEmailTokenAsync(token);
                if (!result)
                {
                    return Redirect($"/Account/VerificationFailed?error=Invalid or expired verification token");
                }

                // Redirect to success page
                return Redirect("/Account/EmailVerified");
            }
            catch (Exception ex)
            {
                return Redirect($"/Account/VerificationFailed?error=An error occurred during verification. Please try again.");
            }
        }

        // POST: api/UserApi/{id}/resend-verification
        [HttpPost("{id}/resend-verification")]
        public async Task<IActionResult> ResendVerificationEmail(Guid id)
        {
            try
            {
                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var result = await _userService.ResendVerificationEmailAsync(id, baseUrl);
                
                if (!result)
                {
                    return BadRequest(new { error = "Unable to resend verification email. User may already be verified or email was sent recently." });
                }

                return Ok(new { message = "Verification email sent successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }

        // GET: api/UserApi/check-verification/{token}
        [HttpGet("check-verification/{token}")]
        public async Task<ActionResult<object>> CheckVerificationToken(string token)
        {
            try
            {
                var isValid = await _userService.IsTokenValidAsync(token);
                var tokenInfo = await _userService.GetVerificationTokenAsync(token);
                
                return Ok(new 
                { 
                    isValid = isValid,
                    token = token,
                    expiresAt = tokenInfo?.ExpiresAt,
                    used = tokenInfo?.Used ?? true
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Internal server error", message = ex.Message });
            }
        }


    }

    // Request DTOs
    public class RegisterRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
    }

    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class AssignRoleRequest
    {
        public string? MethodType { get; set; }
    }
} 