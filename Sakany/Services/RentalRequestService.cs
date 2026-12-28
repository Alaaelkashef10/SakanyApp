using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Services
{
    public class RentalRequestService : IRentalRequestService
    {
        private readonly SakanyDbContext _context;
        private readonly IPdfService _pdfService;
        private readonly IEmailService _emailService;
        private readonly INotificationService _notificationService;

        public RentalRequestService(
            SakanyDbContext context,
            IPdfService pdfService,
            IEmailService emailService,
            INotificationService notificationService)
        {
            _context = context;
            _pdfService = pdfService;
            _emailService = emailService;
            _notificationService = notificationService;
        }

        public async Task<PaginatedList<Request>> GetRequestsAsync(
            string userId, string? role, int pageNumber, int pageSize)
        {
            var query = _context.Request
                .Include(r => r.Client)
                .Include(r => r.Property)
                    .ThenInclude(p => p.Owner)
                .AsQueryable();

            if (role == "Owner")
                query = query.Where(r => r.Property.OwnerID == userId);
            else if (role == "Tenant")
                query = query.Where(r => r.ClientID == userId);

            return await PaginatedList<Request>.CreateAsync(
                query.OrderByDescending(r => r.Date), pageNumber, pageSize);
        }

        public async Task<Request?> GetByIdAsync(string id)
        {
            return await _context.Request
                .Include(r => r.Client)
                .Include(r => r.Property)
                    .ThenInclude(p => p.Owner)
                .FirstOrDefaultAsync(m => m.ID == id);
        }

        public async Task<List<Property>> GetAvailablePropertiesAsync()
        {
            return await _context.Property
                .Where(p => p.Status == PropertyStatus.Available && p.AvailableRooms > 0)
                .OrderBy(p => p.City)
                .ToListAsync();
        }

        public async Task<RequestCreateResult> CreateAsync(
            Request request, string tenantId, string? tenantName)
        {
            request.ClientID = tenantId;

            var property = await _context.Property.FindAsync(request.PropertyID);
            if (property == null)
                return RequestCreateResult.PropertyNotFound;

            var result = RequestCreateResult.Created;
            if (property.Status != PropertyStatus.Available)
                result |= RequestCreateResult.PropertyUnavailable;
            if (property.AvailableRooms <= 0)
                result |= RequestCreateResult.NoAvailableRooms;
            if (await _context.Request.AnyAsync(r =>
                    r.ClientID == tenantId &&
                    r.PropertyID == request.PropertyID &&
                    r.Status == RequestStatus.Pending))
                result |= RequestCreateResult.AlreadyPending;

            if (result != RequestCreateResult.Created)
                return result;

            request.ID = Guid.NewGuid().ToString();
            request.Date = DateTime.Now;
            request.Status = RequestStatus.Pending;
            _context.Add(request);
            await _context.SaveChangesAsync();

            await _notificationService.CreateAsync(
                property.OwnerID,
                "🏠 New Rental Request",
                $"{tenantName} requested your property at {property.Address}.");

            return RequestCreateResult.Created;
        }

        public async Task<RequestUpdateResult> UpdateStatusAsync(
            string id, RequestStatus status, string userId, string? role)
        {
            var original = await _context.Request.FirstOrDefaultAsync(r => r.ID == id);
            if (original == null) return RequestUpdateResult.NotFound;

            if (role == "Owner")
            {
                var prop = await _context.Property.FindAsync(original.PropertyID);
                if (prop?.OwnerID != userId)
                    return RequestUpdateResult.AccessDenied;
            }

            var result = RequestUpdateResult.Updated;

            if (original.Status == RequestStatus.Pending && status == RequestStatus.Approved)
            {
                var approveResult = await ApproveAsync(original);
                if (approveResult == RequestUpdateResult.NoAvailableRooms)
                    return approveResult;
                result = approveResult;
            }

            if (original.Status == RequestStatus.Pending && status == RequestStatus.Rejected)
            {
                var property = await _context.Property.FindAsync(original.PropertyID);
                await _notificationService.CreateAsync(
                    original.ClientID,
                    "❌ Request Rejected",
                    $"Your request for {property?.Address ?? "a property"} was rejected by the owner.");
            }

            original.Status = status;
            await _context.SaveChangesAsync();

            return result;
        }

        private async Task<RequestUpdateResult> ApproveAsync(Request original)
        {
            var existingContract = await _context.Contract
                .FirstOrDefaultAsync(c => c.RequestID == original.ID);
            if (existingContract != null)
                return RequestUpdateResult.UpdatedWithContractExistsWarning;

            var property = await _context.Property.FindAsync(original.PropertyID);
            if (property == null || property.AvailableRooms <= 0)
                return RequestUpdateResult.NoAvailableRooms;

            property.AvailableRooms -= 1;
            if (property.AvailableRooms == 0)
                property.Status = PropertyStatus.Rented;

            var contract = new Contract
            {
                ID = Guid.NewGuid().ToString(),
                RequestID = original.ID,
                OwnerID = property.OwnerID,
                TenantID = original.ClientID,
                PropertyID = property.ID,
                StartDate = DateTime.Now,
                EndDate = DateTime.Now.AddMonths(12),
                Amount = property.Price,
                Status = ContractStatus.Active
            };

            _context.Add(contract);
            await _context.SaveChangesAsync();

            var fullContract = await _context.Contract
                .Include(c => c.Owner)
                .Include(c => c.Tenant)
                .Include(c => c.Property)
                .FirstAsync(c => c.ID == contract.ID);

            byte[] pdf = _pdfService.GenerateContractPdf(fullContract);
            string subject = $"Sakany — Your Rental Contract #{fullContract.ID[..8].ToUpper()}";

            string ownerBody = $"""
                <p>Dear <strong>{fullContract.Owner?.Name}</strong>,</p>
                <p>A rental contract has been created for your property at
                   <strong>{fullContract.Property?.Address}, {fullContract.Property?.City}</strong>.</p>
                <p>Please find the contract PDF attached.</p>
                <br/>
                <p style="color:#888;font-size:12px;">— Sakany Team</p>
                """;

            string tenantBody = $"""
                <p>Dear <strong>{fullContract.Tenant?.Name}</strong>,</p>
                <p>Congratulations! Your rental request has been approved for
                   <strong>{fullContract.Property?.Address}, {fullContract.Property?.City}</strong>.</p>
                <p>Please find your rental contract PDF attached.</p>
                <br/>
                <p style="color:#888;font-size:12px;">— Sakany Team</p>
                """;

            string fileName = $"contract_{fullContract.ID[..8].ToUpper()}.pdf";

            try
            {
                await _emailService.SendEmailWithAttachmentAsync(
                    fullContract.Owner!.Email, fullContract.Owner.Name,
                    subject, ownerBody, pdf, fileName);

                await _emailService.SendEmailWithAttachmentAsync(
                    fullContract.Tenant!.Email, fullContract.Tenant.Name,
                    subject, tenantBody, pdf, fileName);

                await _notificationService.CreateAsync(
                    original.ClientID,
                    "🎉 Request Approved!",
                    $"Your request for {property.Address} is approved. A contract has been created and emailed to you.");
                await _notificationService.CreateAsync(
                    property.OwnerID,
                    "✅ Request Approved",
                    $"You approved a request for {property.Address}. Contract generated and emailed.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Email Error] {ex.Message}");
                return RequestUpdateResult.UpdatedWithEmailWarning;
            }

            return RequestUpdateResult.Updated;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            var request = await _context.Request.FindAsync(id);
            if (request == null) return false;

            _context.Request.Remove(request);
            await _context.SaveChangesAsync();

            return true;
        }

        public bool Exists(string id) => _context.Request.Any(e => e.ID == id);
    }
}
