using Schuldenbuch.Core.DTOs.DebtDtos;

namespace Schuldenbuch.Core.Interfaces
{
    public interface IDebtService
    {
        Task<AddDebtStatusDto> AddDebtAsync(AddDebtDto dto, int userId);

        Task<DeleteDebtResultDto> DeleteDebtAsync(int id, int userId);

        Task<UpdateDebtResultDto> UpdateDebtAsync(int id, string amount, int userId);
    }
}
