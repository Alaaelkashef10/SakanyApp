using Microsoft.AspNetCore.Mvc;
using Sakany.Services;

namespace Sakany.Controllers
{
    public class DashboardController : Controller
    {
        private readonly IStatisticsService _statisticsService;

        public DashboardController(IStatisticsService statisticsService)
        {
            _statisticsService = statisticsService;
        }

        public async Task<IActionResult> Index()
        {
            var stats = await _statisticsService.GetDashboardStatisticsAsync();

            ViewBag.UsersCount = stats.UsersCount;
            ViewBag.PropertiesCount = stats.PropertiesCount;
            ViewBag.RequestsCount = stats.RequestsCount;
            ViewBag.ReviewsCount = stats.ReviewsCount;
            ViewBag.ContractsCount = stats.ContractsCount;
            ViewBag.ReportsCount = stats.ReportsCount;
            ViewBag.AvailableProperties = stats.AvailableProperties;
            ViewBag.RentedProperties = stats.RentedProperties;
            ViewBag.PendingRequests = stats.PendingRequests;
            ViewBag.ApprovedRequests = stats.ApprovedRequests;
            ViewBag.AdminCount = stats.AdminCount;
            ViewBag.OwnerCount = stats.OwnerCount;
            ViewBag.TenantCount = stats.TenantCount;
            ViewBag.RecentRequests = stats.RecentRequests;
            ViewBag.RecentProperties = stats.RecentProperties;
            ViewBag.RecentReports = stats.RecentReports;
            ViewBag.AvgRating = stats.AvgRating;

            return View();
        }
    }
}
