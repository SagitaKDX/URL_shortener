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
                model.TotalClicks = await _context.Urls.SumAsync(u => u.ClickCount);
                model.ActiveUsers = await _context.Users.CountAsync(u => u.IsActive);

                var weekAgo = DateTime.UtcNow.AddDays(-7);
                model.RecentUsers = await _context.Users.CountAsync(u => u.CreatedAt >= weekAgo);
                model.RecentUrls = await _context.Urls.CountAsync(u => u.CreatedDate >= weekAgo);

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

                // Get top performing URLs from ShortUrl table sorted by UsageCount (top 5)
                model.TopUrls = (await _shortUrlService.GetTopUrlsAsync(5)).ToList();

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
        public async Task<IActionResult> Urls(string search = "", string sortBy = "UsageCount", string sortDirection = "desc", int page = 1)
        {
            if (!await IsAdminAsync())
            {
                TempData["ErrorMessage"] = "Access denied. Admin privileges required.";
                return RedirectToAction("Index", "Home");
            }

            try
            {
                const int pageSize = 15;
                
                // Use the new ShortUrl system instead of the old Urls table
                var result = await _shortUrlService.GetShortUrlsForAdminAsync(search, sortBy, sortDirection, page, pageSize);
                
                var totalPages = (int)Math.Ceiling((double)result.TotalCount / pageSize);

                var shortUrlViewModels = result.ShortUrls.Select(su => new ShortUrlWithUsersViewModel
                {
                    ShortUrl = su.ShortUrl,
                    SavedByUsers = su.SavedBy.Select(cu => cu.User!).Where(u => u != null).ToList(),
                    TotalSaves = su.TotalSaves
                }).ToList();

                var model = new AdminShortUrlManagementViewModel
                {
                    ShortUrls = shortUrlViewModels,
                    TotalUrls = result.TotalCount,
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
        public async Task<IActionResult> ToggleUrlStatus(Guid id)
        {
            if (!await IsAdminAsync())
            {
                return Json(new { success = false, message = "Access denied. Admin privileges required." });
            }

            try
            {
                var shortUrl = await _context.ShortUrls.FindAsync(id);
                if (shortUrl == null)
                {
                    return Json(new { success = false, message = "URL not found." });
                }

                shortUrl.IsActive = !shortUrl.IsActive;
                await _context.SaveChangesAsync();

                return Json(new { 
                    success = true, 
                    message = $"URL {(shortUrl.IsActive ? "activated" : "deactivated")} successfully.",
                    isActive = shortUrl.IsActive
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
        public async Task<IActionResult> DeleteUrl(Guid id)
        {
            if (!await IsAdminAsync())
            {
                return Json(new { success = false, message = "Access denied. Admin privileges required." });
            }

            try
            {
                var shortUrl = await _context.ShortUrls.FindAsync(id);
                if (shortUrl == null)
                {
                    return Json(new { success = false, message = "URL not found." });
                }

                // Also remove all associated CreatedUrl records
                var createdUrls = await _context.CreatedUrls.Where(cu => cu.ShortUrlId == id).ToListAsync();
                _context.CreatedUrls.RemoveRange(createdUrls);
                
                _context.ShortUrls.Remove(shortUrl);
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
