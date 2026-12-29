using Schuldenbuch.Core.Entities;

namespace Schuldenbuch.Core.Interfaces
{
    public interface IExpenseRepository
    {
        Task AddAsync(ExpenseEntity expense);
        Task<List<ExpenseEntity>> GetForMonthAsync(int userId, int year, int month);
        Task<List<ExpenseEntity>> GetForYearAsync(int userId, int year);
        Task<bool> DeleteOwnedAsync(int id, int userId);
    }
}