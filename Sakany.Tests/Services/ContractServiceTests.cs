using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;
using Sakany.Services;

namespace Sakany.Tests.Services
{
    public class ContractServiceTests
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
                new Property { ID = "property-1", OwnerID = "owner-1", Price = 5000, Address = "12 Nile Street, Cairo", AvailableRooms = 2, Type = PropertyType.Apartment, Status = PropertyStatus.Available, City = "Cairo", BedRooms = 3, BathRooms = 1, Area = 120 },
                new Property { ID = "property-2", OwnerID = "owner-2", Price = 7000, Address = "34 Palm Street, Giza", AvailableRooms = 1, Type = PropertyType.Apartment, Status = PropertyStatus.Available, City = "Giza", BedRooms = 2, BathRooms = 1, Area = 90 },
                new Property { ID = "property-3", OwnerID = "owner-1", Price = 9000, Address = "56 Sea Road, Alexandria", AvailableRooms = 3, Type = PropertyType.Apartment, Status = PropertyStatus.Available, City = "Alexandria", BedRooms = 4, BathRooms = 2, Area = 150 });

            context.Request.AddRange(
                new Request { ID = "request-1", ClientID = "tenant-1", PropertyID = "property-1", Status = RequestStatus.Approved },
                new Request { ID = "request-2", ClientID = "tenant-1", PropertyID = "property-2", Status = RequestStatus.Approved },
                new Request { ID = "request-3", ClientID = "tenant-2", PropertyID = "property-3", Status = RequestStatus.Approved });

            context.Contract.AddRange(
                new Contract
                {
                    ID = "contract-1",
                    RequestID = "request-1",
                    OwnerID = "owner-1",
                    TenantID = "tenant-1",
                    PropertyID = "property-1",
                    StartDate = new DateTime(2026, 1, 1),
                    Amount = 5000,
                    Status = ContractStatus.Active
                },
                new Contract
                {
                    ID = "contract-2",
                    RequestID = "request-2",
                    OwnerID = "owner-2",
                    TenantID = "tenant-1",
                    PropertyID = "property-2",
                    StartDate = new DateTime(2026, 2, 1),
                    Amount = 7000,
                    Status = ContractStatus.Active
                },
                new Contract
                {
                    ID = "contract-3",
                    RequestID = "request-3",
                    OwnerID = "owner-1",
                    TenantID = "tenant-2",
                    PropertyID = "property-3",
                    StartDate = new DateTime(2026, 3, 1),
                    Amount = 9000,
                    Status = ContractStatus.Expired
                });

            await context.SaveChangesAsync();
        }

        [Fact]
        public async Task GetContractsAsync_ReturnsOnlyOwnerContracts_ForOwner()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ContractService(context);

            var contracts = await service.GetContractsAsync("owner-1", "Owner");

            Assert.Equal(2, contracts.Count);
            Assert.All(contracts, c => Assert.Equal("owner-1", c.OwnerID));
        }

        [Fact]
        public async Task GetContractsAsync_ReturnsOnlyTenantContracts_ForTenant()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ContractService(context);

            var contracts = await service.GetContractsAsync("tenant-1", "Tenant");

            Assert.Equal(2, contracts.Count);
            Assert.All(contracts, c => Assert.Equal("tenant-1", c.TenantID));
        }

        [Fact]
        public async Task GetContractsAsync_ReturnsAllContracts_ForAdmin()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ContractService(context);

            var contracts = await service.GetContractsAsync("admin-1", "Admin");

            Assert.Equal(3, contracts.Count);
        }

        [Fact]
        public async Task GetContractsAsync_OrdersByStartDateDescending()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ContractService(context);

            var contracts = await service.GetContractsAsync("admin-1", "Admin");

            Assert.Equal("contract-3", contracts[0].ID);
            Assert.Equal("contract-1", contracts[2].ID);
        }

        [Fact]
        public async Task GetByIdAsync_ReturnsContract_WhenItExists()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ContractService(context);

            var contract = await service.GetByIdAsync("contract-1");

            Assert.NotNull(contract);
            Assert.Equal("owner-1", contract.OwnerID);
        }

        [Fact]
        public async Task GetByIdAsync_ReturnsNull_WhenItDoesNotExist()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ContractService(context);

            Assert.Null(await service.GetByIdAsync("missing"));
        }

        [Fact]
        public async Task UpdateAsync_ChangesStatusAndEndDate()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ContractService(context);
            var endDate = new DateTime(2026, 12, 31);

            var updated = await service.UpdateAsync("contract-1", ContractStatus.Canceled, endDate);

            Assert.True(updated);
            var contract = await context.Contract.FindAsync("contract-1");
            Assert.Equal(ContractStatus.Canceled, contract!.Status);
            Assert.Equal(endDate, contract.EndDate);
        }

        [Fact]
        public async Task UpdateAsync_ReturnsFalse_WhenContractDoesNotExist()
        {
            using var context = CreateContext();
            await SeedAsync(context);
            var service = new ContractService(context);

            var updated = await service.UpdateAsync("missing", ContractStatus.Canceled, null);

            Assert.False(updated);
        }
    }
}
