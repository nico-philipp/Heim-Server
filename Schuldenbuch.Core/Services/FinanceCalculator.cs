using System;

namespace Schuldenbuch.Core.Services
{
    // Berechnung von Zahltagen und Restsumme für Finanz-Einträge
    public static class FinanceCalculator
    {
        // Zahltag im Monat. In kurzen Monaten wird der letzte Tag des Monats genommen.
        public static DateOnly DueInMonth(int year, int month, int paymentDay)
        {
            int day = Math.Min(paymentDay, DateTime.DaysInMonth(year, month));
            return new DateOnly(year, month, day);
        }

        // Nächster Zahltag ab heute. Ein Zahltag von heute gilt noch als offen.
        // Liefert null, wenn das Enddatum schon überschritten ist.
        public static DateOnly? NextDueDate(DateOnly start, int paymentDay, DateOnly? end, DateOnly today)
        {
            var from = start > today ? start : today;
            var candidate = DueInMonth(from.Year, from.Month, paymentDay);

            if (candidate < from)
            {
                var nextMonth = from.AddMonths(1);
                candidate = DueInMonth(nextMonth.Year, nextMonth.Month, paymentDay);
            }

            if (end.HasValue && candidate > end.Value)
            {
                return null;
            }

            return candidate;
        }

        // Anzahl der Zahltage, die seit dem Beginn bereits vor heute liegen.
        // Zählt nicht über das Enddatum hinaus.
        public static int PaymentsBefore(DateOnly start, int paymentDay, DateOnly? end, DateOnly today)
        {
            int count = 0;
            var cursor = new DateOnly(start.Year, start.Month, 1);

            while (true)
            {
                var due = DueInMonth(cursor.Year, cursor.Month, paymentDay);

                if (due >= today)
                {
                    break;
                }

                if (end.HasValue && due > end.Value)
                {
                    break;
                }

                if (due >= start)
                {
                    count++;
                }

                cursor = cursor.AddMonths(1);
            }

            return count;
        }

        // Restsumme: Summe minus bereits gezahlte Raten, nie unter null
        public static decimal? RemainingAmount(decimal? total, decimal rate, int paidCount)
        {
            if (!total.HasValue)
            {
                return null;
            }

            var remaining = total.Value - rate * paidCount;
            return remaining < 0 ? 0 : remaining;
        }
    }
}