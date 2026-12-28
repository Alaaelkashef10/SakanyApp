using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Tests.Services
{
    public class RentalRequestServiceTests
    {
        private class FakePdfService : IPdfService
        {
            public byte[] GenerateContractPdf(Contract contract) => new byte[] { 1, 2, 3 };
        }

        private class FakeEmailService : IEmailService
        {
            public List<string> SentTo { get; } = new();
            public bool ThrowOnSend { get; set; }

            public Task SendEmailWithAttachmentAsync(
                string toEmail, string toName, string subject,
                string htmlBody, byte[] attachmentBytes, string attachmentFileName)
            {
                if (ThrowOnSend) throw new InvalidOperationException("SMTP down");
                SentTo.Add(toEmail);
                return Task.CompletedTask;
            }
        }

        private static SakanyDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<SakanyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new SakanyDbContext(options);
        }

        private static async Task SeedAsync(SakanyDbContext context, int availableRooms = 2)
        {
            context.User.AddRange(
                new User { ID = "owner-1", Name = "Owner One", Email = "owner@example.com", Password = "secret1", Phone = "01012345671", Role = UserRole.Owner },
                new User { ID = "tenant-1", Name = "Tenant One", Email = "tenant@example.com", Password = "secret1", Phone = "01012345672", Role = UserRole.Tenant });

            context.Property.Add(new Property
            {
                ID = "property-1",
                OwnerID = "owner-1",
                Price = 5000,
                Address = "12 Nile Street",
                AvailableRooms = availableRooms,
                Type = PropertyType.Apartment,
                Status = PropertyStatus.Available,
                City = "Cairo",
                BedRooms = 3,
                BathRooms = 1,
                Area = 120
            });

            await context.SaveChangesAsync();
        }

        private static RentalRequestService CreateService(
            SakanyDbContext context, FakeEmailService? email = null)
        {
            return new RentalRequestService(
                context,
                new FakePdfService(),
                email ?? new FakeEmailService(),
                new NotificationService(context));
        }

        private static async Task<Request> CreatePendingRequestAsync(RentalRequestService service)
        {
            var request = new Request { PropertyID = "property-1" };
            var result = await service.CreateAsync(request, "tenant-1", "Tenant One");
            Assert.Equal(RequestCreateResult.Created, result);
            return request;
        }

        [Fact]
        public async Task CreateAsync_CreatesPendingRequestAndNotifiesOwner()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = CreateService(context);

            var request = await CreatePendingRequestAsync(service);

            Assert.Equal(RequestStatus.Pending, request.Status);
            var notification = await context.Notification.SingleAsync();
            Assert.Equal("owner-1", notification.UserID);
        }

        [Fact]
        public async Task CreateAsync_ReturnsAlreadyPending_ForSecondRequest()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = CreateService(context);
            await CreatePendingRequestAsync(service);

            var result = await service.CreateAsync(
                new Request { PropertyID = "property-1" }, "tenant-1", "Tenant One");

            Assert.True(result.HasFlag(RequestCreateResult.AlreadyPending));
            Assert.Equal(1, await context.Request.CountAsync());
        }

        [Fact]
        public async Task CreateAsync_ReturnsPropertyNotFound_ForMissingProperty()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = CreateService(context);

            var result = await service.CreateAsync(
                new Request { PropertyID = "missing" }, "tenant-1", "Tenant One");

            Assert.Equal(RequestCreateResult.PropertyNotFound, result);
        }

        [Fact]
        public async Task UpdateStatusAsync_ApproveCreatesContractDecrementsRoomsAndEmailsBoth()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var email = new FakeEmailService();
            var service = CreateService(context, email);
            var request = await CreatePendingRequestAsync(service);

            var result = await service.UpdateStatusAsync(
                request.ID, RequestStatus.Approved, "owner-1", "Owner");

            Assert.Equal(RequestUpdateResult.Updated, result);
            Assert.Equal(RequestStatus.Approved,
                (await context.Request.FindAsync(request.ID))!.Status);

            var contract = await context.Contract.SingleAsync();
            Assert.Equal("owner-1", contract.OwnerID);
            Assert.Equal("tenant-1", contract.TenantID);
            Assert.Equal(5000, contract.Amount);
            Assert.Equal(ContractStatus.Active, contract.Status);

            Assert.Equal(1, (await context.Property.FindAsync("property-1"))!.AvailableRooms);
            Assert.Equal(new[] { "owner@example.com", "tenant@example.com" }, email.SentTo);
            Assert.Equal(3, await context.Notification.CountAsync());
        }

        [Fact]
        public async Task UpdateStatusAsync_ApproveLastRoomMarksPropertyRented()
        {
            using var context = CreateContext();
            await SeedAsync(context, availableRooms: 1);
            var service = CreateService(context);
            var request = await CreatePendingRequestAsync(service);

            await service.UpdateStatusAsync(request.ID, RequestStatus.Approved, "owner-1", "Owner");

            var property = await context.Property.FindAsync("property-1");
            Assert.Equal(0, property!.AvailableRooms);
            Assert.Equal(PropertyStatus.Rented, property.Status);
        }

        [Fact]
        public async Task UpdateStatusAsync_ApproveWithNoRoomsKeepsRequestPending()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = CreateService(context);
            var request = await CreatePendingRequestAsync(service);

            var property = await context.Property.FindAsync("property-1");
            property!.AvailableRooms = 0;
            await context.SaveChangesAsync();

            var result = await service.UpdateStatusAsync(
                request.ID, RequestStatus.Approved, "owner-1", "Owner");

            Assert.Equal(RequestUpdateResult.NoAvailableRooms, result);
            Assert.Equal(RequestStatus.Pending,
                (await context.Request.FindAsync(request.ID))!.Status);
            Assert.Equal(0, await context.Contract.CountAsync());
        }

        [Fact]
        public async Task UpdateStatusAsync_EmailFailureStillApprovesWithWarning()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = CreateService(context, new FakeEmailService { ThrowOnSend = true });
            var request = await CreatePendingRequestAsync(service);

            var result = await service.UpdateStatusAsync(
                request.ID, RequestStatus.Approved, "owner-1", "Owner");

            Assert.Equal(RequestUpdateResult.UpdatedWithEmailWarning, result);
            Assert.Equal(RequestStatus.Approved,
                (await context.Request.FindAsync(request.ID))!.Status);
            Assert.Equal(1, await context.Contract.CountAsync());
        }

        [Fact]
        public async Task UpdateStatusAsync_RejectNotifiesTenant()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = CreateService(context);
            var request = await CreatePendingRequestAsync(service);

            var result = await service.UpdateStatusAsync(
                request.ID, RequestStatus.Rejected, "owner-1", "Owner");

            Assert.Equal(RequestUpdateResult.Updated, result);
            Assert.Equal(RequestStatus.Rejected,
                (await context.Request.FindAsync(request.ID))!.Status);
            Assert.Contains(await context.Notification.ToListAsync(),
                n => n.UserID == "tenant-1");
            Assert.Equal(0, await context.Contract.CountAsync());
        }

        [Fact]
        public async Task UpdateStatusAsync_OwnerCannotManageOthersRequests()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = CreateService(context);
            var request = await CreatePendingRequestAsync(service);

            var result = await service.UpdateStatusAsync(
                request.ID, RequestStatus.Approved, "owner-2", "Owner");

            Assert.Equal(RequestUpdateResult.AccessDenied, result);
            Assert.Equal(RequestStatus.Pending,
                (await context.Request.FindAsync(request.ID))!.Status);
        }

        [Fact]
        public async Task GetRequestsAsync_FiltersByRole()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = CreateService(context);
            await CreatePendingRequestAsync(service);

            Assert.Equal(1, (await service.GetRequestsAsync("owner-1", "Owner", 1, 10)).TotalCount);
            Assert.Equal(0, (await service.GetRequestsAsync("owner-2", "Owner", 1, 10)).TotalCount);
            Assert.Equal(1, (await service.GetRequestsAsync("tenant-1", "Tenant", 1, 10)).TotalCount);
            Assert.Equal(1, (await service.GetRequestsAsync("admin-1", "Admin", 1, 10)).TotalCount);
        }
    }
}
