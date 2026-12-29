using Microsoft.EntityFrameworkCore;
using Schuldenbuch.Core.Entities;
using Schuldenbuch.Core.Interfaces;

namespace Server.Database
{
    public class ExpenseRepository : IExpenseRepository
    {
        private readonly SchuldenbuchContext _context;

        public ExpenseRepository(SchuldenbuchContext context)
        {
            _context = context;
        }

        public async Task AddAsync(ExpenseEntity expense)
        {
            await _context.Expenses.AddAsync(expense);
            await _context.SaveChangesAsync();
        }

        public async Task<List<ExpenseEntity>> GetForMonthAsync(int userId, int year, int month)
        {
            var start = new DateOnly(year, month, 1);
            var end = start.AddMonths(1);

            return await _context.Expenses
                .Where(e => e.UserId == userId && e.Date >= start && e.Date < end)
                .OrderByDescending(e => e.Date)
                .ToListAsync();
        }

        public async Task<List<ExpenseEntity>> GetForYearAsync(int userId, int year)
        {
            var start = new DateOnly(year, 1, 1);
            var end = start.AddYears(1);

            return await _context.Expenses
                .Where(e => e.UserId == userId && e.Date >= start && e.Date < end)
                .ToListAsync();
        }

        // Besitzprüfung direkt in der Abfrage
        public async Task<bool> DeleteOwnedAsync(int id, int userId)
        {
            var entry = await _context.Expenses
                .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);

            if (entry == null) return false;

            _context.Expenses.Remove(entry);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}