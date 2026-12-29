using Schuldenbuch.Core.Entities;

namespace Schuldenbuch.Core.DTOs.ExpenseDtos
{
    public class ExpenseRequest
    {
        public decimal Amount { get; set; }
        public DateOnly Date { get; set; }
        public string? Note { get; set; }
        public ExpenseLocation Location { get; set; } = ExpenseLocation.InStore;
    }

    public record MonthlyExpenseDto(int Year, int Month, decimal Total, decimal Online, decimal InStore);
}