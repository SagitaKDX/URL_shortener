using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using shortenerURL_vibing.Models;
using shortenerURL_vibing.Models.ViewModels;
using shortenerURL_vibing.Services;

namespace shortenerURL_vibing.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IShortUrlService _shortUrlService;

        public HomeController(ILogger<HomeController> logger, IShortUrlService shortUrlService)
        {
            _logger = logger;
            _shortUrlService = shortUrlService;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var model = new HomeViewModel();
                
                // Get top 5 performing URLs to display on homepage
                model.TopPerformingUrls = (await _shortUrlService.GetTopUrlsAsync(5)).ToList();
                
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading home page data");
                // Return empty model if there's an error
                return View(new HomeViewModel());
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
