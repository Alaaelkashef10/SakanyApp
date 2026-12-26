using Sakany.Models;

namespace Sakany.Services
{
    public interface IContractService
    {
        Task<List<Contract>> GetContractsAsync(string userId, string? role);
        Task<Contract?> GetByIdAsync(string id);
        Task<bool> UpdateAsync(string id, ContractStatus status, DateTime? endDate);
    }
}
