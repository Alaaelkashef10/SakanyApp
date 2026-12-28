using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Services
{
    public class ReportService : IReportService
    {
        private readonly SakanyDbContext _context;

        public ReportService(SakanyDbContext context)
        {
            _context = context;
        }

        public async Task<List<Report>> GetReportsAsync(string userId, bool isAdmin)
        {
            var query = _context.Report
                .Include(r => r.Reporter)
                .Include(r => r.Property)
                .AsQueryable();

            if (!isAdmin)
                query = query.Where(r => r.ReporterID == userId);

            return await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
        }

        public async Task<Report?> GetByIdAsync(string id)
        {
            return await _context.Report
                .Include(r => r.Reporter)
                .Include(r => r.Property)
                .FirstOrDefaultAsync(r => r.ID == id);
        }

        public async Task<List<Property>> GetReportablePropertiesAsync(string userId, string? role)
        {
            var propertiesQuery = _context.Property.AsQueryable();
            if (role == "Owner")
                propertiesQuery = propertiesQuery.Where(p => p.OwnerID == userId);

            return await propertiesQuery
                .OrderBy(p => p.City)
                .ThenBy(p => p.Address)
                .ToListAsync();
        }

        public async Task<ReportCreateResult> CreateAsync(Report report, string reporterId, string? role)
        {
            var property = await _context.Property.FindAsync(report.PropertyID);
            if (property == null)
                return ReportCreateResult.PropertyNotFound;
            if (role == "Owner" && property.OwnerID != reporterId)
                return ReportCreateResult.NotOwnerProperty;

            report.ID = Guid.NewGuid().ToString();
            report.ReporterID = reporterId;
            report.Status = ReportStatus.Pending;
            report.CreatedAt = DateTime.Now;

            _context.Add(report);
            await _context.SaveChangesAsync();

            return ReportCreateResult.Created;
        }

        public async Task<bool> UpdateStatusAsync(string id, ReportStatus status)
        {
            var report = await _context.Report.FindAsync(id);
            if (report == null) return false;

            report.Status = status;
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<ReportDeleteResult> DeleteAsync(string id, string userId, bool isAdmin)
        {
            var report = await _context.Report.FindAsync(id);
            if (report == null) return ReportDeleteResult.NotFound;
            if (!isAdmin && report.ReporterID != userId) return ReportDeleteResult.AccessDenied;

            _context.Report.Remove(report);
            await _context.SaveChangesAsync();

            return ReportDeleteResult.Deleted;
        }
    }
}
