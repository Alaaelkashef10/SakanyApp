using Sakany.Models;

namespace Sakany.Services
{
    public enum ReportCreateResult
    {
        Created,
        PropertyNotFound,
        NotOwnerProperty
    }

    public enum ReportDeleteResult
    {
        Deleted,
        NotFound,
        AccessDenied
    }

    public interface IReportService
    {
        Task<List<Report>> GetReportsAsync(string userId, bool isAdmin);
        Task<Report?> GetByIdAsync(string id);
        Task<List<Property>> GetReportablePropertiesAsync(string userId, string? role);
        Task<ReportCreateResult> CreateAsync(Report report, string reporterId, string? role);
        Task<bool> UpdateStatusAsync(string id, ReportStatus status);
        Task<ReportDeleteResult> DeleteAsync(string id, string userId, bool isAdmin);
    }
}
