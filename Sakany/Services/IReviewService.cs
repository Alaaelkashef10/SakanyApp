using Sakany.Models;

namespace Sakany.Services
{
    public enum ReviewCreateResult
    {
        Created,
        InvalidRequest,
        RequestNotApproved,
        AlreadyReviewed
    }

    public enum ReviewUpdateResult
    {
        Updated,
        NotFound,
        NotOwner
    }

    public interface IReviewService
    {
        Task<PaginatedList<Review>> GetReviewsAsync(string? userId, string? role, int pageNumber, int pageSize);
        Task<Review?> GetByIdAsync(string id);
        Task<List<Request>> GetReviewableRequestsAsync(string tenantId);
        Task<ReviewCreateResult> CreateAsync(Review review, string tenantId);
        Task<ReviewUpdateResult> UpdateAsync(string id, Review review, string? userId, bool isTenant);
        Task<ReviewUpdateResult> DeleteAsync(string id, string? userId, bool isTenant);
        bool Exists(string id);
    }
}
