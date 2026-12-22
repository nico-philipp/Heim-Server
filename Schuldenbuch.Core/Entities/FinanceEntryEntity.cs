using System;

namespace Schuldenbuch.Core.Entities
{
    public enum FinanceKind
    {
        Schuld = 0,         // eigene Schuld, die in Raten abbezahlt wird (mit Summe)
        Dauerauftrag = 1    // regelmäßige Zahlung ohne Gesamtsumme
    }

    public class FinanceEntryEntity
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public UserEntity? User { get; set; }

        public string Title { get; set; } = string.Empty;
        public FinanceKind Kind { get; set; }

        // Summe: nur bei einer Schuld gesetzt, sonst null
        public decimal? TotalAmount { get; set; }

        // Rate: Betrag pro Zahlung
        public decimal Rate { get; set; }

        // Erster Zahltag (Beginn)
        public DateOnly StartDate { get; set; }

        // Tag im Monat, an dem gezahlt wird (1-31, in kurzen Monaten letzter Tag)
        public int PaymentDay { get; set; }

        // Abstand zwischen zwei Zahlungen in Monaten (1 = monatlich, 2 = alle 2 Monate, ...)
        public int IntervalMonths { get; set; } = 1;

        // Optional: letzter Zahltag
        public DateOnly? EndDate { get; set; }

        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}