using Microsoft.EntityFrameworkCore;
using Sakany.Data;
using Sakany.Models;

namespace Sakany.Services
{
    public class ContractService : IContractService
    {
        private readonly SakanyDbContext _context;

        public ContractService(SakanyDbContext context)
        {
            _context = context;
        }

        public async Task<List<Contract>> GetContractsAsync(string userId, string? role)
        {
            var query = _context.Contract
                .Include(c => c.Property).Include(c => c.Owner).Include(c => c.Tenant).AsQueryable();

            if (role == "Owner") query = query.Where(c => c.OwnerID == userId);
            else if (role == "Tenant") query = query.Where(c => c.TenantID == userId);

            return await query.OrderByDescending(c => c.StartDate).ToListAsync();
        }

        public async Task<Contract?> GetByIdAsync(string id)
        {
            return await _context.Contract
                .Include(c => c.Property).Include(c => c.Owner)
                .Include(c => c.Tenant).Include(c => c.Request)
                .FirstOrDefaultAsync(c => c.ID == id);
        }

        public async Task<bool> UpdateAsync(string id, ContractStatus status, DateTime? endDate)
        {
            var contract = await _context.Contract.FindAsync(id);
            if (contract == null) return false;

            contract.Status = status;
            contract.EndDate = endDate;
            _context.Update(contract);
            await _context.SaveChangesAsync();

            return true;
        }
    }
}
