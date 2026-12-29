using Schuldenbuch.Core.DTOs.ExpenseDtos;
using Schuldenbuch.Core.Entities;
using Schuldenbuch.Core.Interfaces;

namespace Schuldenbuch.Core.Services
{
    public class ExpenseService : IExpenseService
    {
        private readonly IExpenseRepository _repo;

        public ExpenseService(IExpenseRepository repo)
        {
            _repo = repo;
        }

        public async Task<ExpenseEntity> AddAsync(int userId, ExpenseRequest request)
        {
            var entry = new ExpenseEntity
            {
                UserId = userId,
                Date = request.Date,
                Amount = request.Amount,
                Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
                Location = request.Location
            };

            await _repo.AddAsync(entry);
            return entry;
        }

        public Task<List<ExpenseEntity>> GetMonthAsync(int userId, int year, int month)
            => _repo.GetForMonthAsync(userId, year, month);

        public Task<bool> DeleteAsync(int userId, int id)
            => _repo.DeleteOwnedAsync(id, userId);

        // Summen pro Monat, aufgeteilt nach Online und Im Laden. Monate ohne Einträge fehlen.
        public async Task<List<MonthlyExpenseDto>> GetYearSummaryAsync(int userId, int year)
        {
            var entries = await _repo.GetForYearAsync(userId, year);

            return entries
                .GroupBy(e => e.Date.Month)
                .Select(g => new MonthlyExpenseDto(
                    year,
                    g.Key,
                    g.Sum(e => e.Amount),
                    g.Where(e => e.Location == ExpenseLocation.Online).Sum(e => e.Amount),
                    g.Where(e => e.Location == ExpenseLocation.InStore).Sum(e => e.Amount)))
                .OrderBy(m => m.Month)
                .ToList();
        }
    }
}