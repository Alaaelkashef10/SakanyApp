using Sakany.Models;

namespace Sakany.Services
{
    public interface IPdfService
    {
        byte[] GenerateContractPdf(Contract contract);
    }
}
