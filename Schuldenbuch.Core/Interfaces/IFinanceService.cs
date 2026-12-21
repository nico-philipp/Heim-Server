using Schuldenbuch.Core.DTOs.FinanceDtos;

namespace Schuldenbuch.Core.Interfaces
{
    public interface IFinanceService
    {
        Task<FinanceResultDto> AddAsync(AddFinanceEntryDto dto, int userId);

        Task<List<FinanceEntryDto>> GetAllAsync(int userId);

        Task<FinanceResultDto> DeleteAsync(int id, int userId);
    }
}