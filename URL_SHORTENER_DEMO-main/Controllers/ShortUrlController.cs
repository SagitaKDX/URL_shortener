using Microsoft.AspNetCore.Mvc;
using shortenerURL_vibing.Models;
using shortenerURL_vibing.Models.ViewModels;
using shortenerURL_vibing.Services;

namespace shortenerURL_vibing.Controllers
{
    public class ShortUrlController : Controller
    {
        private readonly IShortUrlService _shortUrlService;
        private readonly IUserService _userService;
        private readonly ILogger<ShortUrlController> _logger;

        public ShortUrlController(IShortUrlService shortUrlService, IUserService userService, ILogger<ShortUrlController> logger)
        {
            _shortUrlService = shortUrlService;
            _userService = userService;
            _logger = logger;
        }

        // GET: ShortUrl/Create
        public IActionResult Create()
        {
            var model = new CreateShortUrlViewModel();
            
            // Set defaults for authenticated users (session-based auth)
            var userIdString = HttpContext.Session.GetString("UserId");
            _logger.LogInformation("[Create GET] Session UserId: {UserId}", userIdString);
            model.SaveToAccount = !string.IsNullOrEmpty(userIdString);

            return View(model);
        }

        // POST: ShortUrl/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateShortUrlViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // Get user ID from session if logged in and wants to save
                Guid? userId = null;
                var userIdString = HttpContext.Session.GetString("UserId");
                _logger.LogInformation("[Create POST] Requested SaveToAccount: {SaveToAccount}, Session UserId: {UserId}", model.SaveToAccount, userIdString);
                if (model.SaveToAccount && Guid.TryParse(userIdString, out var parsedUserId))
                {
                    _logger.LogInformation("[Create POST] Parsed UserId: {UserId}", parsedUserId);
                    userId = parsedUserId;
                }

                var result = await _shortUrlService.CreateShortUrlAsync(
                    model.OriginalUrl, 
                    userId, 
                    null, // No custom alias support for users
                    model.Title, 
                    model.Notes);

                var resultModel = new ShortUrlResultViewModel
                {
                    ShortUrl = result.ShortUrl,
                    FullShortUrl = $"{Request.Scheme}://{Request.Host}/{result.ShortUrl.Code}",
                    IsExisting = result.IsExisting,
                    IsSaved = result.CreatedUrl != null,
                    CreatedUrl = result.CreatedUrl
                };

                TempData["SuccessMessage"] = result.IsExisting 
                    ? "URL already exists and has been reused!" 
                    : "URL shortened successfully!";

                return View("Result", resultModel);
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "An error occurred while creating the short URL. Please try again.");
                return View(model);
            }
        }

        // POST: ShortUrl/CreateAjax - AJAX endpoint for quick URL creation
        [HttpPost]
        public async Task<IActionResult> CreateAjax([FromBody] CreateShortUrlAjaxRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.OriginalUrl))
            {
                _logger.LogWarning("[CreateAjax] Missing OriginalUrl in request");
                return Json(new { success = false, message = "URL is required" });
            }

            try
            {
                // For non-registered users, don't save to account
                Guid? userId = null;
                var userIdString = HttpContext.Session.GetString("UserId");
                _logger.LogInformation("[CreateAjax] Request SaveToAccount: {SaveToAccount}, Session UserId: {UserId}", request.SaveToAccount, userIdString);
                if (request.SaveToAccount && Guid.TryParse(userIdString, out var parsedUserId))
                {
                    _logger.LogInformation("[CreateAjax] Parsed UserId: {UserId}", parsedUserId);
                    userId = parsedUserId;
                }

                var result = await _shortUrlService.CreateShortUrlAsync(
                    request.OriginalUrl,
                    userId,
                    null, // No custom alias for quick creation
                    request.Title,
                    request.Notes);

                return Json(new { 
                    success = true, 
                    code = result.ShortUrl.Code,
                    fullUrl = $"{Request.Scheme}://{Request.Host}/{result.ShortUrl.Code}",
                    isExisting = result.IsExisting
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "An error occurred while creating the short URL" });
            }
        }

        // GET: ShortUrl/MyUrls
        public async Task<IActionResult> MyUrls(string searchTerm = "", string sortBy = "CreatedDate", string sortDirection = "desc", int page = 1)
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            _logger.LogInformation("[MyUrls] Session UserId: {UserId}", userIdString);
            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
            {
                _logger.LogWarning("[MyUrls] No valid session user. Redirecting to Login");
                return RedirectToAction("Login", "Account");
            }

            const int pageSize = 10;
            _logger.LogInformation("[MyUrls] Fetching user URLs. userId={UserId}, search='{Search}', sortBy={SortBy}, dir={SortDir}, page={Page}", userId, searchTerm, sortBy, sortDirection, page);
            var result = await _shortUrlService.GetUserUrlsAsync(userId, searchTerm, sortBy, sortDirection, page, pageSize);
            _logger.LogInformation("[MyUrls] Retrieved {Count} of {Total} created URLs for userId={UserId}", result.CreatedUrls.Count, result.TotalCount, userId);

            var viewModel = new UserUrlsViewModel
            {
                CreatedUrls = result.CreatedUrls.Select(cu => new CreatedUrlViewModel
                {
                    CreatedUrl = cu,
                    ShortUrl = cu.ShortUrl,
                    FullShortUrl = $"{Request.Scheme}://{Request.Host}/{cu.ShortUrl.Code}"
                }).ToList(),
                TotalUrls = result.TotalCount,
                CurrentPage = page,
                TotalPages = (int)Math.Ceiling((double)result.TotalCount / pageSize),
                SearchTerm = searchTerm,
                SortBy = sortBy,
                SortDirection = sortDirection
            };

            return View(viewModel);
        }

        // GET: ShortUrl/Edit/{id}
        public async Task<IActionResult> Edit(Guid id)
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            _logger.LogInformation("[Edit GET] Session UserId: {UserId}", userIdString);
            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var createdUrl = await _shortUrlService.GetCreatedUrlByIdAsync(id);
            if (createdUrl == null || createdUrl.UserId != userId)
            {
                _logger.LogWarning("[Edit GET] CreatedUrl not found or unauthorized. id={Id}, owner={Owner}, currentUser={User}", id, createdUrl?.UserId, userId);
                return NotFound();
            }

            var viewModel = new EditCreatedUrlViewModel
            {
                Id = createdUrl.Id,
                ShortUrlId = createdUrl.ShortUrlId,
                OriginalUrl = createdUrl.ShortUrl.OriginalUrl,
                Code = createdUrl.ShortUrl.Code,
                Title = createdUrl.Title,
                Notes = createdUrl.Notes
            };

            return View(viewModel);
        }

        // POST: ShortUrl/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditCreatedUrlViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userIdString = HttpContext.Session.GetString("UserId");
            _logger.LogInformation("[Edit POST] Session UserId: {UserId}", userIdString);
            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var success = await _shortUrlService.UpdateCreatedUrlAsync(
                    model.Id, 
                    userId, 
                    model.Title, 
                    model.Notes);

                if (success)
                {
                    _logger.LogInformation("[Edit POST] Updated CreatedUrl id={Id} for userId={UserId}", model.Id, userId);
                    TempData["SuccessMessage"] = "URL updated successfully!";
                    return RedirectToAction("MyUrls");
                }
                else
                {
                    _logger.LogWarning("[Edit POST] Update failed for CreatedUrl id={Id} and userId={UserId}", model.Id, userId);
                    ModelState.AddModelError("", "URL not found or you don't have permission to edit it.");
                    return View(model);
                }
            }
            catch (Exception)
            {
                _logger.LogError("[Edit POST] Exception updating CreatedUrl id={Id} for userId={UserId}", model.Id, userId);
                ModelState.AddModelError("", "An error occurred while updating the URL. Please try again.");
                return View(model);
            }
        }

        // POST: ShortUrl/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            _logger.LogInformation("[Delete] Session UserId: {UserId}", userIdString);
            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
            {
                return Json(new { success = false, message = "User not found" });
            }

            try
            {
                var success = await _shortUrlService.DeleteCreatedUrlAsync(id, userId);
                
                if (success)
                {
                    _logger.LogInformation("[Delete] Deleted CreatedUrl id={Id} for userId={UserId}", id, userId);
                    return Json(new { success = true, message = "URL deleted successfully" });
                }
                else
                {
                    _logger.LogWarning("[Delete] Delete failed for CreatedUrl id={Id}, userId={UserId}", id, userId);
                    return Json(new { success = false, message = "URL not found or you don't have permission to delete it" });
                }
            }
            catch (Exception)
            {
                _logger.LogError("[Delete] Exception deleting CreatedUrl id={Id} for userId={UserId}", id, userId);
                return Json(new { success = false, message = "An error occurred while deleting the URL" });
            }
        }

        // GET: ShortUrl/Analytics/{id}
        public async Task<IActionResult> Analytics(Guid id)
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            _logger.LogInformation("[Analytics] Session UserId: {UserId}", userIdString);
            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var createdUrl = await _shortUrlService.GetCreatedUrlByIdAsync(id);
            if (createdUrl == null || createdUrl.UserId != userId)
            {
                _logger.LogWarning("[Analytics] CreatedUrl not found or unauthorized. id={Id}, owner={Owner}, currentUser={User}", id, createdUrl?.UserId, userId);
                return NotFound();
            }

            var analytics = await _shortUrlService.GetUrlAnalyticsAsync(createdUrl.ShortUrlId);
            
            var viewModel = new UrlAnalyticsViewModel
            {
                ShortUrl = analytics.ShortUrl,
                FullShortUrl = $"{Request.Scheme}://{Request.Host}/{analytics.ShortUrl.Code}",
                TotalUsage = analytics.TotalUsage,
                CreatedDate = analytics.CreatedDate,
                SavedByUsers = analytics.SavedByUsers
            };

            return View(viewModel);
        }

        // GET: /{code} - URL redirection (maintaining compatibility)
        public async Task<IActionResult> RedirectToUrl(string shortCode)
        {
            if (string.IsNullOrEmpty(shortCode))
            {
                return NotFound();
            }

            try
            {
                var originalUrl = await _shortUrlService.GetOriginalUrlAsync(shortCode);
                
                if (string.IsNullOrEmpty(originalUrl))
                {
                    return NotFound();
                }

                // Increment usage count when a short link is used
                await _shortUrlService.IncrementUsageCountAsync(shortCode);

                return Redirect(originalUrl);
            }
            catch (Exception)
            {
                return NotFound();
            }
        }
    }
}
