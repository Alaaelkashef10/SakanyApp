using Sakany.Models;

namespace Sakany.Services
{
    [Flags]
    public enum RequestCreateResult
    {
        Created = 0,
        PropertyNotFound = 1,
        PropertyUnavailable = 2,
        NoAvailableRooms = 4,
        AlreadyPending = 8
    }

    public enum RequestUpdateResult
    {
        Updated,
        UpdatedWithContractExistsWarning,
        UpdatedWithEmailWarning,
        NotFound,
        AccessDenied,
        NoAvailableRooms
    }

    public interface IRentalRequestService
    {
        Task<PaginatedList<Request>> GetRequestsAsync(
            string userId, string? role, int pageNumber, int pageSize);
        Task<Request?> GetByIdAsync(string id);
        Task<List<Property>> GetAvailablePropertiesAsync();
        Task<RequestCreateResult> CreateAsync(Request request, string tenantId, string? tenantName);
        Task<RequestUpdateResult> UpdateStatusAsync(
            string id, RequestStatus status, string userId, string? role);
        Task<bool> DeleteAsync(string id);
        bool Exists(string id);
    }
}
