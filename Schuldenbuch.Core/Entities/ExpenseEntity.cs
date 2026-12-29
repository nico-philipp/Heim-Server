namespace Schuldenbuch.Core.Entities
{
    public enum ExpenseLocation
    {
        Online = 0,
        InStore = 1
    }

    public class ExpenseEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public UserEntity? User { get; set; }

        public DateOnly Date { get; set; }
        public decimal Amount { get; set; }
        public string? Note { get; set; }
        public ExpenseLocation Location { get; set; } = ExpenseLocation.InStore;
    }
}