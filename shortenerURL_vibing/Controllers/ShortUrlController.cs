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

        public ShortUrlController(IShortUrlService shortUrlService, IUserService userService)
        {
            _shortUrlService = shortUrlService;
            _userService = userService;
        }

        // GET: ShortUrl/Create
        public IActionResult Create()
        {
            var model = new CreateShortUrlViewModel();
            
            // Set defaults for authenticated users
            if (User.Identity?.IsAuthenticated == true)
            {
                model.SaveToAccount = true;
            }
            else
            {
                model.SaveToAccount = false;
            }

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
                // Get user ID if authenticated and wants to save
                Guid? userId = null;
                if (User.Identity?.IsAuthenticated == true && model.SaveToAccount)
                {
                    var user = await _userService.GetUserByEmailAsync(User.Identity.Name!);
                    userId = user?.Id;
                }

                var result = await _shortUrlService.CreateShortUrlAsync(
                    model.OriginalUrl, 
                    userId, 
                    null, // No custom alias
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
                return Json(new { success = false, message = "URL is required" });
            }

            try
            {
                // For non-registered users, don't save to account
                Guid? userId = null;
                if (User.Identity?.IsAuthenticated == true && request.SaveToAccount)
                {
                    var user = await _userService.GetUserByEmailAsync(User.Identity.Name!);
                    userId = user?.Id;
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
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _userService.GetUserByEmailAsync(User.Identity.Name!);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            const int pageSize = 10;
            var result = await _shortUrlService.GetUserUrlsAsync(user.Id, searchTerm, sortBy, sortDirection, page, pageSize);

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
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _userService.GetUserByEmailAsync(User.Identity.Name!);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var createdUrl = await _shortUrlService.GetCreatedUrlByIdAsync(id);
            if (createdUrl == null || createdUrl.UserId != user.Id)
            {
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

            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _userService.GetUserByEmailAsync(User.Identity.Name!);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var success = await _shortUrlService.UpdateCreatedUrlAsync(
                    model.Id, 
                    user.Id, 
                    model.Title, 
                    model.Notes);

                if (success)
                {
                    TempData["SuccessMessage"] = "URL updated successfully!";
                    return RedirectToAction("MyUrls");
                }
                else
                {
                    ModelState.AddModelError("", "URL not found or you don't have permission to edit it.");
                    return View(model);
                }
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "An error occurred while updating the URL. Please try again.");
                return View(model);
            }
        }

        // POST: ShortUrl/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Json(new { success = false, message = "Authentication required" });
            }

            var user = await _userService.GetUserByEmailAsync(User.Identity.Name!);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found" });
            }

            try
            {
                var success = await _shortUrlService.DeleteCreatedUrlAsync(id, user.Id);
                
                if (success)
                {
                    return Json(new { success = true, message = "URL deleted successfully" });
                }
                else
                {
                    return Json(new { success = false, message = "URL not found or you don't have permission to delete it" });
                }
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "An error occurred while deleting the URL" });
            }
        }

        // GET: ShortUrl/Analytics/{id}
        public async Task<IActionResult> Analytics(Guid id)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _userService.GetUserByEmailAsync(User.Identity.Name!);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var createdUrl = await _shortUrlService.GetCreatedUrlByIdAsync(id);
            if (createdUrl == null || createdUrl.UserId != user.Id)
            {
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

                return Redirect(originalUrl);
            }
            catch (Exception)
            {
                return NotFound();
            }
        }
    }
}
