using Schuldenbuch.Core.DTOs.ExpenseDtos;
using Schuldenbuch.Core.Entities;

namespace Schuldenbuch.Core.Interfaces
{
    public interface IExpenseService
    {
        Task<ExpenseEntity> AddAsync(int userId, ExpenseRequest request);
        Task<List<ExpenseEntity>> GetMonthAsync(int userId, int year, int month);
        Task<List<MonthlyExpenseDto>> GetYearSummaryAsync(int userId, int year);
        Task<bool> DeleteAsync(int userId, int id);
    }
}