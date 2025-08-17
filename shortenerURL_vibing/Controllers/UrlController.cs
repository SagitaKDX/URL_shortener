using Microsoft.AspNetCore.Mvc;
using shortenerURL_vibing.Models;
using shortenerURL_vibing.Services;

namespace shortenerURL_vibing.Controllers
{
    public class UrlController : Controller
    {
        private readonly IUrlService _urlService;
        private readonly IShortUrlService _shortUrlService;

        public UrlController(IUrlService urlService, IShortUrlService shortUrlService)
        {
            _urlService = urlService;
            _shortUrlService = shortUrlService;
        }

        // GET: Url
        public async Task<IActionResult> Index()
        {
            var urls = await _urlService.GetRegisteredUsersUrlsAsync();
            return View(urls);
        }

        // GET: Url/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Url/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("OriginalUrl")] UrlModel urlModel)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Create shortened URL without saving to user's CreatedUrls
                    var result = await _shortUrlService.CreateShortUrlAsync(urlModel.OriginalUrl);
                    
                    // Check if user is registered
                    var userId = HttpContext.Session.GetString("UserId");
                    bool isUserRegistered = !string.IsNullOrEmpty(userId);
                    
                    // Create result view model
                    var resultViewModel = new CreateUrlResultViewModel
                    {
                        OriginalUrl = urlModel.OriginalUrl,
                        ShortCode = result.ShortUrl.Code,
                        ShortenedUrl = $"{Request.Scheme}://{Request.Host}/{result.ShortUrl.Code}",
                        IsUserRegistered = isUserRegistered,
                        IsExistingUrl = result.IsExisting,
                        ShortUrl = result.ShortUrl
                    };
                    
                    return View("Result", resultViewModel);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"An error occurred while creating the shortened URL: {ex.Message}");
                }
            }
            return View(urlModel);
        }

        // POST: Url/SaveToCreated
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveToCreated(string shortCode, string title = "", string notes = "")
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out Guid userId))
            {
                TempData["ErrorMessage"] = "You must be logged in to save URLs.";
                return RedirectToAction("Create");
            }

            try
            {
                // Get the ShortUrl by code first
                var shortUrl = await _shortUrlService.GetShortUrlByCodeAsync(shortCode);
                if (shortUrl == null)
                {
                    TempData["ErrorMessage"] = "Short URL not found.";
                    return RedirectToAction("Create");
                }

                // Save to user's created URLs
                await _shortUrlService.SaveUrlForUserAsync(userId, shortUrl.Id, title, notes);
                TempData["SuccessMessage"] = "URL saved to your created URLs successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error saving URL: {ex.Message}";
                return RedirectToAction("Create");
            }
        }

        // GET: Url/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var urlModel = await _urlService.GetUrlByIdAsync(id.Value);
            if (urlModel == null)
                return NotFound();

            return View(urlModel);
        }

        // POST: Url/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,OriginalUrl,CustomAlias,IsActive")] UrlModel urlModel)
        {
            if (id != urlModel.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Check if custom alias is unique if changed
                    var existingUrl = await _urlService.GetUrlByIdAsync(id);
                    if (existingUrl?.CustomAlias != urlModel.CustomAlias && 
                        !string.IsNullOrEmpty(urlModel.CustomAlias))
                    {
                        if (!await _urlService.IsCustomAliasUniqueAsync(urlModel.CustomAlias))
                        {
                            ModelState.AddModelError("CustomAlias", "This custom alias is already in use.");
                            return View(urlModel);
                        }
                    }

                    await _urlService.UpdateUrlAsync(urlModel);
                    TempData["SuccessMessage"] = "URL updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception)
                {
                    ModelState.AddModelError("", "An error occurred while updating the URL.");
                }
            }
            return View(urlModel);
        }

        // GET: Url/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var urlModel = await _urlService.GetUrlByIdAsync(id.Value);
            if (urlModel == null)
                return NotFound();

            return View(urlModel);
        }

        // POST: Url/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var result = await _urlService.DeleteUrlAsync(id);
            if (result)
            {
                TempData["SuccessMessage"] = "URL deleted successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to delete URL.";
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: Url/RedirectToUrl/{shortCode}
        public async Task<IActionResult> RedirectToUrl(string shortCode)
        {
            if (string.IsNullOrEmpty(shortCode))
                return NotFound();

            try
            {
                // First try the new ShortUrl system
                var shortUrl = await _shortUrlService.GetShortUrlByCodeAsync(shortCode);
                if (shortUrl != null && shortUrl.IsActive)
                {
                    // Increment usage count
                    await _shortUrlService.IncrementUsageCountAsync(shortCode);
                    
                    // Redirect to the original URL
                    return Redirect(shortUrl.OriginalUrl);
                }

                // Fallback to old system for backward compatibility
                var urlModel = await _urlService.GetUrlByShortCodeAsync(shortCode);
                if (urlModel != null && urlModel.IsActive)
                {
                    // Increment click count for old system
                    await _urlService.IncrementClickCountAsync(urlModel.Id);
                    
                    return Redirect(urlModel.OriginalUrl);
                }

                // If not found in either system
                return NotFound("Short URL not found or has been deactivated.");
            }
            catch (Exception)
            {
                return StatusCode(500, "An error occurred while processing your request.");
            }
        }

        // GET: Url/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var urlModel = await _urlService.GetUrlByIdAsync(id.Value);
            if (urlModel == null)
                return NotFound();

            return View(urlModel);
        }
    }
}
