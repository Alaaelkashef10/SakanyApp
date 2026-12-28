using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Tests.Services
{
    public class ReportServiceTests
    {
        private static SakanyDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<SakanyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new SakanyDbContext(options);
        }

        private static async Task SeedAsync(SakanyDbContext context)
        {
            context.User.AddRange(
                new User { ID = "owner-1", Name = "Owner One", Email = "owner1@example.com", Password = "secret1", Phone = "01012345671", Role = UserRole.Owner },
                new User { ID = "owner-2", Name = "Owner Two", Email = "owner2@example.com", Password = "secret1", Phone = "01012345672", Role = UserRole.Owner },
                new User { ID = "tenant-1", Name = "Tenant One", Email = "tenant1@example.com", Password = "secret1", Phone = "01012345673", Role = UserRole.Tenant },
                new User { ID = "tenant-2", Name = "Tenant Two", Email = "tenant2@example.com", Password = "secret1", Phone = "01012345674", Role = UserRole.Tenant });

            context.Property.AddRange(
                new Property { ID = "property-1", OwnerID = "owner-1", Price = 5000, Address = "12 Nile Street", AvailableRooms = 2, Type = PropertyType.Apartment, Status = PropertyStatus.Available, City = "Cairo", BedRooms = 3, BathRooms = 1, Area = 120 },
                new Property { ID = "property-2", OwnerID = "owner-2", Price = 4000, Address = "5 Palm Road", AvailableRooms = 1, Type = PropertyType.Apartment, Status = PropertyStatus.Available, City = "Giza", BedRooms = 2, BathRooms = 1, Area = 90 });

            await context.SaveChangesAsync();
        }

        private static Report NewReport(string propertyId) => new()
        {
            PropertyID = propertyId,
            Reason = "Broken heater"
        };

        [Fact]
        public async Task CreateAsync_CreatesPendingReport()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReportService(context);

            var result = await service.CreateAsync(NewReport("property-1"), "tenant-1", "Tenant");

            Assert.Equal(ReportCreateResult.Created, result);
            var report = await context.Report.SingleAsync();
            Assert.Equal("tenant-1", report.ReporterID);
            Assert.Equal(ReportStatus.Pending, report.Status);
        }

        [Fact]
        public async Task CreateAsync_ReturnsPropertyNotFound_ForMissingProperty()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReportService(context);

            var result = await service.CreateAsync(NewReport("missing"), "tenant-1", "Tenant");

            Assert.Equal(ReportCreateResult.PropertyNotFound, result);
            Assert.Equal(0, await context.Report.CountAsync());
        }

        [Fact]
        public async Task CreateAsync_ReturnsNotOwnerProperty_ForOwnerReportingOthersProperty()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReportService(context);

            var result = await service.CreateAsync(NewReport("property-2"), "owner-1", "Owner");

            Assert.Equal(ReportCreateResult.NotOwnerProperty, result);
            Assert.Equal(0, await context.Report.CountAsync());
        }

        [Fact]
        public async Task GetReportsAsync_ReturnsOwnOnlyUnlessAdmin()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReportService(context);
            await service.CreateAsync(NewReport("property-1"), "tenant-1", "Tenant");
            await service.CreateAsync(NewReport("property-1"), "tenant-2", "Tenant");

            Assert.Single(await service.GetReportsAsync("tenant-1", isAdmin: false));
            Assert.Equal(2, (await service.GetReportsAsync("admin-1", isAdmin: true)).Count);
        }

        [Fact]
        public async Task GetReportablePropertiesAsync_FiltersToOwnersProperties()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReportService(context);

            var ownerProperties = await service.GetReportablePropertiesAsync("owner-1", "Owner");
            var tenantProperties = await service.GetReportablePropertiesAsync("tenant-1", "Tenant");

            Assert.Single(ownerProperties);
            Assert.Equal("property-1", ownerProperties[0].ID);
            Assert.Equal(2, tenantProperties.Count);
        }

        [Fact]
        public async Task UpdateStatusAsync_UpdatesStatus()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReportService(context);
            var report = NewReport("property-1");
            await service.CreateAsync(report, "tenant-1", "Tenant");

            Assert.True(await service.UpdateStatusAsync(report.ID, ReportStatus.Reviewed));
            Assert.Equal(ReportStatus.Reviewed, (await context.Report.FindAsync(report.ID))!.Status);
            Assert.False(await service.UpdateStatusAsync("missing", ReportStatus.Reviewed));
        }

        [Fact]
        public async Task DeleteAsync_OnlyReporterOrAdminCanDelete()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ReportService(context);
            var report = NewReport("property-1");
            await service.CreateAsync(report, "tenant-1", "Tenant");

            Assert.Equal(ReportDeleteResult.AccessDenied,
                await service.DeleteAsync(report.ID, "tenant-2", isAdmin: false));
            Assert.Equal(1, await context.Report.CountAsync());

            Assert.Equal(ReportDeleteResult.Deleted,
                await service.DeleteAsync(report.ID, "admin-1", isAdmin: true));
            Assert.Equal(0, await context.Report.CountAsync());
        }
    }
}
