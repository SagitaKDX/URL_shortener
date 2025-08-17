using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using shortenerURL_vibing.Data;
using shortenerURL_vibing.Models;
using shortenerURL_vibing.Models.ViewModels;
using shortenerURL_vibing.Services;

namespace shortenerURL_vibing.Controllers
{
    /*
     * AdminController handles administrative functions and dashboard
     * Provides role-based access control for admin users only
     * Manages users, roles, and URLs with comprehensive CRUD operations
     * Includes dashboard with statistics and recent activity monitoring
     */
    public class AdminController : Controller
    {
        private readonly IUserService _userService;
        private readonly IUrlService _urlService;
        private readonly IShortUrlService _shortUrlService;
        private readonly UrlDbContext _context;
        private readonly ILogger<AdminController> _logger;

        public AdminController(IUserService userService, IUrlService urlService, IShortUrlService shortUrlService, UrlDbContext context, ILogger<AdminController> logger)
        {
            _userService = userService;
            _urlService = urlService;
            _shortUrlService = shortUrlService;
            _context = context;
            _logger = logger;
        }

        // Admin authorization check
        private async Task<bool> IsAdminAsync()
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
            {
                return false;
            }

            try
            {
                return await _userService.HasRoleAsync(userId, "Admin");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking admin role for user {UserId}", userId);
                return false;
            }
        }

        // GET: Admin/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            if (!await IsAdminAsync())
            {
                TempData["ErrorMessage"] = "Access denied. Admin privileges required.";
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var model = new AdminDashboardViewModel();

                // Get statistics
                model.TotalUsers = await _context.Users.CountAsync();
                model.TotalUrls = await _context.Urls.CountAsync();
                model.TotalShortUrls = await _context.ShortUrls.CountAsync();
                model.TotalClicks = await _context.Urls.SumAsync(u => u.ClickCount);
                model.TotalUsage = await _context.ShortUrls.SumAsync(s => s.UsageCount);
                model.ActiveUsers = await _context.Users.CountAsync(u => u.IsActive);

                var weekAgo = DateTime.UtcNow.AddDays(-7);
                model.RecentUsers = await _context.Users.CountAsync(u => u.CreatedAt >= weekAgo);
                model.RecentUrls = await _context.Urls.CountAsync(u => u.CreatedDate >= weekAgo);
                model.RecentShortUrls = await _context.ShortUrls.CountAsync(s => s.CreatedDate >= weekAgo);

                // Get recent registrations (last 5)
                model.RecentUserRegistrations = await _context.Users
                    .OrderByDescending(u => u.CreatedAt)
                    .Take(5)
                    .ToListAsync();

                // Get recent URLs (last 5)
                model.RecentUrlsCreated = await _context.Urls
                    .Include(u => u.User)
                    .Where(u => u.IsActive)
                    .OrderByDescending(u => u.CreatedDate)
                    .Take(5)
                    .ToListAsync();

                // Get recent ShortUrls (last 5)
                model.RecentShortUrlsCreated = await _context.ShortUrls
                    .Where(s => s.IsActive)
                    .OrderByDescending(s => s.CreatedDate)
                    .Take(5)
                    .ToListAsync();

                // Get top clicked URLs (top 5) - Legacy system
                model.TopUrls = await _context.Urls
                    .Include(u => u.User)
                    .Where(u => u.IsActive)
                    .OrderByDescending(u => u.ClickCount)
                    .Take(5)
                    .ToListAsync();

                // Get top performing ShortUrls by usage count (top 10)
                model.TopShortUrls = await _context.ShortUrls
                    .Where(s => s.IsActive && s.UsageCount > 0)
                    .OrderByDescending(s => s.UsageCount)
                    .Take(10)
                    .ToListAsync();

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading admin dashboard");
                TempData["ErrorMessage"] = "An error occurred while loading the dashboard.";
                return RedirectToAction("Index", "Home");
            }
        }

        // GET: Admin/Users
        public async Task<IActionResult> Users(string search = "", string sortBy = "CreatedAt", string sortDirection = "desc", int page = 1)
        {
            if (!await IsAdminAsync())
            {
                TempData["ErrorMessage"] = "Access denied. Admin privileges required.";
                return RedirectToAction("Index", "Home");
            }

            try
            {
                const int pageSize = 10;
                var query = _context.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).AsQueryable();

                // Search functionality
                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(u => u.Email.Contains(search) || 
                                           (u.DisplayName != null && u.DisplayName.Contains(search)));
                }

                // Sorting
                query = sortBy.ToLower() switch
                {
                    "email" => sortDirection == "asc" ? query.OrderBy(u => u.Email) : query.OrderByDescending(u => u.Email),
                    "displayname" => sortDirection == "asc" ? query.OrderBy(u => u.DisplayName) : query.OrderByDescending(u => u.DisplayName),
                    "isactive" => sortDirection == "asc" ? query.OrderBy(u => u.IsActive) : query.OrderByDescending(u => u.IsActive),
                    "emailconfirmed" => sortDirection == "asc" ? query.OrderBy(u => u.EmailConfirmed) : query.OrderByDescending(u => u.EmailConfirmed),
                    _ => sortDirection == "asc" ? query.OrderBy(u => u.CreatedAt) : query.OrderByDescending(u => u.CreatedAt)
                };

                var totalUsers = await query.CountAsync();
                var totalPages = (int)Math.Ceiling((double)totalUsers / pageSize);

                var users = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var userViewModels = new List<UserWithRolesViewModel>();
                foreach (var user in users)
                {
                    var urlCount = await _context.Urls.CountAsync(u => u.UserId == user.Id);
                    var totalClicks = await _context.Urls.Where(u => u.UserId == user.Id).SumAsync(u => u.ClickCount);

                    userViewModels.Add(new UserWithRolesViewModel
                    {
                        User = user,
                        Roles = user.UserRoles.Select(ur => ur.Role).ToList(),
                        UrlCount = urlCount,
                        TotalClicks = totalClicks
                    });
                }

                var availableRoles = await _context.Roles.ToListAsync();

                var model = new AdminUserManagementViewModel
                {
                    Users = userViewModels,
                    AvailableRoles = availableRoles,
                    TotalUsers = totalUsers,
                    CurrentPage = page,
                    TotalPages = totalPages,
                    SearchTerm = search,
                    SortBy = sortBy,
                    SortDirection = sortDirection
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading users management page");
                TempData["ErrorMessage"] = "An error occurred while loading users.";
                return RedirectToAction("Dashboard");
            }
        }

        // GET: Admin/EditUser/{id}
        public async Task<IActionResult> EditUser(Guid id)
        {
            if (!await IsAdminAsync())
            {
                TempData["ErrorMessage"] = "Access denied. Admin privileges required.";
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var user = await _context.Users
                    .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                    .FirstOrDefaultAsync(u => u.Id == id);

                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found.";
                    return RedirectToAction("Users");
                }

                var availableRoles = await _context.Roles.ToListAsync();
                var currentRoles = user.UserRoles.Select(ur => ur.Role).ToList();

                var model = new EditUserViewModel
                {
                    Id = user.Id,
                    Email = user.Email,
                    DisplayName = user.DisplayName,
                    IsActive = user.IsActive,
                    EmailConfirmed = user.EmailConfirmed,
                    SelectedRoleIds = currentRoles.Select(r => r.Id).ToList(),
                    AvailableRoles = availableRoles,
                    CurrentRoles = currentRoles
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit user page for user {UserId}", id);
                TempData["ErrorMessage"] = "An error occurred while loading user details.";
                return RedirectToAction("Users");
            }
        }

        // POST: Admin/EditUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(EditUserViewModel model)
        {
            if (!await IsAdminAsync())
            {
                TempData["ErrorMessage"] = "Access denied. Admin privileges required.";
                return RedirectToAction("Index", "Home");
            }

            if (!ModelState.IsValid)
            {
                // Reload available roles for the view
                model.AvailableRoles = await _context.Roles.ToListAsync();
                return View(model);
            }

            try
            {
                var user = await _context.Users
                    .Include(u => u.UserRoles)
                    .FirstOrDefaultAsync(u => u.Id == model.Id);

                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found.";
                    return RedirectToAction("Users");
                }

                // Update user properties
                user.Email = model.Email;
                user.DisplayName = model.DisplayName;
                user.IsActive = model.IsActive;
                user.EmailConfirmed = model.EmailConfirmed;

                // Update roles
                // Remove existing roles
                _context.UserRoles.RemoveRange(user.UserRoles);

                // Add new roles
                foreach (var roleId in model.SelectedRoleIds)
                {
                    var userRole = new UserRole
                    {
                        UserId = user.Id,
                        RoleId = roleId
                    };
                    _context.UserRoles.Add(userRole);
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "User updated successfully.";
                return RedirectToAction("Users");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user {UserId}", model.Id);
                ModelState.AddModelError("", "An error occurred while updating the user.");
                model.AvailableRoles = await _context.Roles.ToListAsync();
                return View(model);
            }
        }

        // POST: Admin/DeleteUser/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            if (!await IsAdminAsync())
            {
                return Json(new { success = false, message = "Access denied. Admin privileges required." });
            }

            try
            {
                var user = await _context.Users
                    .Include(u => u.UserRoles)
                    .Include(u => u.Urls)
                    .FirstOrDefaultAsync(u => u.Id == id);

                if (user == null)
                {
                    return Json(new { success = false, message = "User not found." });
                }

                // Check if this is the last admin
                var isAdmin = user.UserRoles.Any(ur => ur.Role.Name == "Admin");
                if (isAdmin)
                {
                    var adminCount = await _context.UserRoles
                        .Include(ur => ur.Role)
                        .CountAsync(ur => ur.Role.Name == "Admin");

                    if (adminCount <= 1)
                    {
                        return Json(new { success = false, message = "Cannot delete the last admin user." });
                    }
                }

                // Deactivate URLs instead of deleting them (for data integrity)
                foreach (var url in user.Urls)
                {
                    url.IsActive = false;
                }

                // Remove user roles
                _context.UserRoles.RemoveRange(user.UserRoles);

                // Remove the user
                _context.Users.Remove(user);

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "User deleted successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user {UserId}", id);
                return Json(new { success = false, message = "An error occurred while deleting the user." });
            }
        }

        // GET: Admin/Urls
        public async Task<IActionResult> Urls(string search = "", string sortBy = "CreatedDate", string sortDirection = "desc", int page = 1)
        {
            if (!await IsAdminAsync())
            {
                TempData["ErrorMessage"] = "Access denied. Admin privileges required.";
                return RedirectToAction("Index", "Home");
            }

            try
            {
                const int pageSize = 15;
                var query = _context.Urls.Include(u => u.User).AsQueryable();

                // Search functionality
                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(u => u.OriginalUrl.Contains(search) || 
                                           u.ShortenedUrl.Contains(search) ||
                                           (u.CustomAlias != null && u.CustomAlias.Contains(search)) ||
                                           (u.User != null && u.User.Email.Contains(search)));
                }

                // Sorting
                query = sortBy.ToLower() switch
                {
                    "originalurl" => sortDirection == "asc" ? query.OrderBy(u => u.OriginalUrl) : query.OrderByDescending(u => u.OriginalUrl),
                    "shortenedurl" => sortDirection == "asc" ? query.OrderBy(u => u.ShortenedUrl) : query.OrderByDescending(u => u.ShortenedUrl),
                    "clickcount" => sortDirection == "asc" ? query.OrderBy(u => u.ClickCount) : query.OrderByDescending(u => u.ClickCount),
                    "isactive" => sortDirection == "asc" ? query.OrderBy(u => u.IsActive) : query.OrderByDescending(u => u.IsActive),
                    _ => sortDirection == "asc" ? query.OrderBy(u => u.CreatedDate) : query.OrderByDescending(u => u.CreatedDate)
                };

                var totalUrls = await query.CountAsync();
                var totalPages = (int)Math.Ceiling((double)totalUrls / pageSize);

                var urls = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var urlViewModels = urls.Select(url => new UrlWithUserViewModel
                {
                    Url = url,
                    User = url.User
                }).ToList();

                var model = new AdminUrlManagementViewModel
                {
                    Urls = urlViewModels,
                    TotalUrls = totalUrls,
                    CurrentPage = page,
                    TotalPages = totalPages,
                    SearchTerm = search,
                    SortBy = sortBy,
                    SortDirection = sortDirection
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading URLs management page");
                TempData["ErrorMessage"] = "An error occurred while loading URLs.";
                return RedirectToAction("Dashboard");
            }
        }

        // POST: Admin/ToggleUrlStatus/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUrlStatus(int id)
        {
            if (!await IsAdminAsync())
            {
                return Json(new { success = false, message = "Access denied. Admin privileges required." });
            }

            try
            {
                var url = await _context.Urls.FindAsync(id);
                if (url == null)
                {
                    return Json(new { success = false, message = "URL not found." });
                }

                url.IsActive = !url.IsActive;
                await _context.SaveChangesAsync();

                return Json(new { 
                    success = true, 
                    message = $"URL {(url.IsActive ? "activated" : "deactivated")} successfully.",
                    isActive = url.IsActive
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling URL status for URL {UrlId}", id);
                return Json(new { success = false, message = "An error occurred while updating the URL status." });
            }
        }

        // POST: Admin/DeleteUrl/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUrl(int id)
        {
            if (!await IsAdminAsync())
            {
                return Json(new { success = false, message = "Access denied. Admin privileges required." });
            }

            try
            {
                var url = await _context.Urls.FindAsync(id);
                if (url == null)
                {
                    return Json(new { success = false, message = "URL not found." });
                }

                _context.Urls.Remove(url);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "URL deleted successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting URL {UrlId}", id);
                return Json(new { success = false, message = "An error occurred while deleting the URL." });
            }
        }

        // GET: Admin/BackToUserView
        public IActionResult BackToUserView()
        {
            TempData["SuccessMessage"] = "Switched back to user view.";
            return RedirectToAction("Index", "Home");
        }
    }
}
