using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class HomeController : Controller
    {
        private readonly IStatisticsService _statisticsService;

        public HomeController(IStatisticsService statisticsService)
        {
            _statisticsService = statisticsService;
        }

        public async Task<IActionResult> Index(string? city, string? type)
        {
            var stats = await _statisticsService.GetHomeStatisticsAsync(city, type);

            ViewBag.UsersCount = stats.UsersCount;
            ViewBag.PropertiesCount = stats.PropertiesCount;
            ViewBag.RequestsCount = stats.RequestsCount;
            ViewBag.ReviewsCount = stats.ReviewsCount;
            ViewBag.Cities = stats.Cities;
            ViewBag.SelectedCity = city;
            ViewBag.SelectedType = type;

            return View(stats.LatestProperties);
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
