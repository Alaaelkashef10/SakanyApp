using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Services
{
    public class StatisticsService : IStatisticsService
    {
        private readonly SakanyDbContext _context;

        public StatisticsService(SakanyDbContext context)
        {
            _context = context;
        }

        public async Task<HomeStatistics> GetHomeStatisticsAsync(string? city, string? type)
        {
            var query = _context.Property
                .Include(p => p.Owner)
                .Include(p => p.Image)
                .Where(p => p.Status == PropertyStatus.Available)
                .AsQueryable();

            if (!string.IsNullOrEmpty(city))
                query = query.Where(p => p.City == city);

            if (!string.IsNullOrEmpty(type) && Enum.TryParse<PropertyType>(type, out var parsedType))
                query = query.Where(p => p.Type == parsedType);

            return new HomeStatistics
            {
                UsersCount = await _context.User.CountAsync(),
                PropertiesCount = await _context.Property.CountAsync(),
                RequestsCount = await _context.Request.CountAsync(),
                ReviewsCount = await _context.Review.CountAsync(),
                Cities = await _context.Property
                    .Select(p => p.City).Distinct().OrderBy(c => c).ToListAsync(),
                LatestProperties = await query
                    .OrderByDescending(p => p.CreatedAt).Take(6).ToListAsync()
            };
        }

        public async Task<DashboardStatistics> GetDashboardStatisticsAsync()
        {
            var avgRating = await _context.Review.AverageAsync(r => (double?)r.Rate) ?? 0;

            return new DashboardStatistics
            {
                UsersCount = await _context.User.CountAsync(),
                PropertiesCount = await _context.Property.CountAsync(),
                RequestsCount = await _context.Request.CountAsync(),
                ReviewsCount = await _context.Review.CountAsync(),
                ContractsCount = await _context.Contract.CountAsync(),
                ReportsCount = await _context.Report.CountAsync(),
                AvailableProperties = await _context.Property
                    .CountAsync(p => p.Status == PropertyStatus.Available),
                RentedProperties = await _context.Property
                    .CountAsync(p => p.Status == PropertyStatus.Rented),
                PendingRequests = await _context.Request
                    .CountAsync(r => r.Status == RequestStatus.Pending),
                ApprovedRequests = await _context.Request
                    .CountAsync(r => r.Status == RequestStatus.Approved),
                AdminCount = await _context.User.CountAsync(u => u.Role == UserRole.Admin),
                OwnerCount = await _context.User.CountAsync(u => u.Role == UserRole.Owner),
                TenantCount = await _context.User.CountAsync(u => u.Role == UserRole.Tenant),
                RecentRequests = await _context.Request
                    .Include(r => r.Client)
                    .Include(r => r.Property)
                    .OrderByDescending(r => r.Date)
                    .Take(5)
                    .ToListAsync(),
                RecentProperties = await _context.Property
                    .Include(p => p.Owner)
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(5)
                    .ToListAsync(),
                RecentReports = await _context.Report
                    .Include(r => r.Reporter)
                    .Include(r => r.Property)
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(5)
                    .ToListAsync(),
                AvgRating = Math.Round(avgRating, 1)
            };
        }
    }
}
