using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Services
{
    public class ReviewService : IReviewService
    {
        private readonly SakanyDbContext _context;

        public ReviewService(SakanyDbContext context)
        {
            _context = context;
        }

        public async Task<PaginatedList<Review>> GetReviewsAsync(
            string? userId, string? role, int pageNumber, int pageSize)
        {
            var query = _context.Review
                .Include(r => r.Client)
                .Include(r => r.Property)
                .Include(r => r.Request)
                .AsQueryable();

            if (role == "Owner")
                query = query.Where(r => r.Property.OwnerID == userId);
            else if (role == "Tenant")
                query = query.Where(r => r.ClientID == userId);

            return await PaginatedList<Review>.CreateAsync(
                query.OrderByDescending(r => r.Date), pageNumber, pageSize);
        }

        public async Task<Review?> GetByIdAsync(string id)
        {
            return await _context.Review
                .Include(r => r.Client)
                .Include(r => r.Property)
                .Include(r => r.Request)
                .FirstOrDefaultAsync(m => m.ID == id);
        }

        public async Task<List<Request>> GetReviewableRequestsAsync(string tenantId)
        {
            return await _context.Request
                .Include(r => r.Property)
                .Where(r => r.ClientID == tenantId &&
                            r.Status == RequestStatus.Approved &&
                            !_context.Review.Any(rv => rv.RequestID == r.ID))
                .ToListAsync();
        }

        public async Task<ReviewCreateResult> CreateAsync(Review review, string tenantId)
        {
            var request = await _context.Request
                .Include(r => r.Property)
                .FirstOrDefaultAsync(r => r.ID == review.RequestID);

            if (request == null || request.ClientID != tenantId)
                return ReviewCreateResult.InvalidRequest;
            if (request.Status != RequestStatus.Approved)
                return ReviewCreateResult.RequestNotApproved;
            if (await _context.Review.AnyAsync(r => r.RequestID == review.RequestID))
                return ReviewCreateResult.AlreadyReviewed;

            review.ID = Guid.NewGuid().ToString();
            review.ClientID = tenantId;
            review.PropertyID = request.PropertyID;
            review.Date = DateTime.Now;

            _context.Add(review);
            await _context.SaveChangesAsync();

            return ReviewCreateResult.Created;
        }

        public async Task<ReviewUpdateResult> UpdateAsync(
            string id, Review review, string? userId, bool isTenant)
        {
            var original = await _context.Review
                .FirstOrDefaultAsync(r => r.ID == id);
            if (original == null) return ReviewUpdateResult.NotFound;
            if (isTenant && original.ClientID != userId) return ReviewUpdateResult.NotOwner;

            original.Rate = review.Rate;
            original.Description = review.Description;

            await _context.SaveChangesAsync();

            return ReviewUpdateResult.Updated;
        }

        public async Task<ReviewUpdateResult> DeleteAsync(string id, string? userId, bool isTenant)
        {
            var review = await _context.Review.FindAsync(id);
            if (review == null) return ReviewUpdateResult.NotFound;
            if (isTenant && review.ClientID != userId) return ReviewUpdateResult.NotOwner;

            _context.Review.Remove(review);
            await _context.SaveChangesAsync();

            return ReviewUpdateResult.Updated;
        }

        public bool Exists(string id) => _context.Review.Any(e => e.ID == id);
    }
}
