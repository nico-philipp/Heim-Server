using System;

namespace Schuldenbuch.Core.DTOs.FinanceDtos
{
    public class AddFinanceEntryDto
    {
        public string Title { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;   // "Schuld" oder "Dauerauftrag"
        public decimal? TotalAmount { get; set; }          // nur bei Schuld
        public decimal Rate { get; set; }
        public DateOnly StartDate { get; set; }            // erster Zahltag (bei laufenden Sachen: nächster Zahltag)
        public int PaymentDay { get; set; }                // 1 bis 31
        public int IntervalMonths { get; set; } = 1;   // 1, 2, 3, 6 oder 12
        public DateOnly? EndDate { get; set; }
        public string? Note { get; set; }
    }

    public class FinanceEntryDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public decimal? TotalAmount { get; set; }
        public decimal Rate { get; set; }
        public DateOnly StartDate { get; set; }
        public int PaymentDay { get; set; }
        public int IntervalMonths { get; set; }
        public DateOnly? EndDate { get; set; }
        public string? Note { get; set; }
        public DateOnly? NextDue { get; set; }
        public decimal? RemainingAmount { get; set; }
        public int? RemainingPayments { get; set; }
        public DateOnly? LastDue { get; set; }
    }

    public enum FinanceStatus
    {
        Success,
        ValidationError,
        NotFound
    }

    public class FinanceResultDto
    {
        public FinanceStatus Status { get; set; }
        public string Message { get; set; } = string.Empty;
        public FinanceEntryDto? Entry { get; set; }
    }
}
