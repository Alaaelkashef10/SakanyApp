using Sakany.Models;

namespace Sakany.Services
{
    public class HomeStatistics
    {
        public int UsersCount { get; set; }
        public int PropertiesCount { get; set; }
        public int RequestsCount { get; set; }
        public int ReviewsCount { get; set; }
        public List<string> Cities { get; set; } = new();
        public List<Property> LatestProperties { get; set; } = new();
    }

    public class DashboardStatistics
    {
        public int UsersCount { get; set; }
        public int PropertiesCount { get; set; }
        public int RequestsCount { get; set; }
        public int ReviewsCount { get; set; }
        public int ContractsCount { get; set; }
        public int ReportsCount { get; set; }
        public int AvailableProperties { get; set; }
        public int RentedProperties { get; set; }
        public int PendingRequests { get; set; }
        public int ApprovedRequests { get; set; }
        public int AdminCount { get; set; }
        public int OwnerCount { get; set; }
        public int TenantCount { get; set; }
        public List<Request> RecentRequests { get; set; } = new();
        public List<Property> RecentProperties { get; set; } = new();
        public List<Report> RecentReports { get; set; } = new();
        public double AvgRating { get; set; }
    }

    public interface IStatisticsService
    {
        Task<HomeStatistics> GetHomeStatisticsAsync(string? city, string? type);
        Task<DashboardStatistics> GetDashboardStatisticsAsync();
    }
}
