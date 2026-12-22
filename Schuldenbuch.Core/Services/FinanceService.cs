using Schuldenbuch.Core.DTOs.FinanceDtos;
using Schuldenbuch.Core.Entities;
using Schuldenbuch.Core.Interfaces;

namespace Schuldenbuch.Core.Services
{
    public class FinanceService : IFinanceService
    {
        private readonly ISchuldenbuchDatabase _db;

        public FinanceService(ISchuldenbuchDatabase db)
        {
            _db = db;
        }

        private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

        public async Task<FinanceResultDto> AddAsync(AddFinanceEntryDto dto, int userId)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                return Error("Bezeichnung darf nicht leer sein.");

            if (!Enum.TryParse<FinanceKind>(dto.Kind, out var kind))
                return Error("Die Art muss 'Schuld' oder 'Dauerauftrag' sein.");

            if (dto.Rate <= 0)
                return Error("Die Rate muss größer als 0 sein.");

            if (dto.PaymentDay < 1 || dto.PaymentDay > 31)
                return Error("Der Zahltag muss zwischen 1 und 31 liegen.");

            if (dto.IntervalMonths < 1 || dto.IntervalMonths > 12)
                return Error("Das Intervall muss zwischen 1 und 12 Monaten liegen.");

            if (dto.EndDate.HasValue && dto.EndDate.Value < dto.StartDate)
                return Error("Das Enddatum darf nicht vor dem Beginn liegen.");

            if (kind == FinanceKind.Schuld && (!dto.TotalAmount.HasValue || dto.TotalAmount.Value <= 0))
                return Error("Bei einer Schuld muss eine Summe größer als 0 angegeben werden.");

            var entry = new FinanceEntryEntity
            {
                UserId = userId,
                Title = dto.Title.Trim(),
                Kind = kind,
                TotalAmount = kind == FinanceKind.Schuld ? dto.TotalAmount : null,
                Rate = dto.Rate,
                StartDate = dto.StartDate,
                PaymentDay = dto.PaymentDay,
                IntervalMonths = dto.IntervalMonths,
                EndDate = dto.EndDate,
                Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            await _db.AddFinanceEntryAsync(entry);

            return new FinanceResultDto
            {
                Status = FinanceStatus.Success,
                Message = $"Eintrag mit ID {entry.Id} gespeichert.",
                Entry = ToDto(entry, Today)
            };
        }

        public async Task<List<FinanceEntryDto>> GetAllAsync(int userId)
        {
            var today = Today;
            var entries = await _db.GetFinanceEntriesAsync(userId);

            return entries
                .Select(e => ToDto(e, today))
                .OrderBy(e => e.NextDue == null)   // Einträge ohne nächsten Zahltag nach hinten
                .ThenBy(e => e.NextDue)
                .ToList();
        }

        public async Task<FinanceResultDto> DeleteAsync(int id, int userId)
        {
            var entry = await _db.GetOwnedFinanceEntryAsync(id, userId);

            if (entry == null)
            {
                return new FinanceResultDto
                {
                    Status = FinanceStatus.NotFound,
                    Message = $"Kein Eintrag mit der ID {id} gefunden."
                };
            }

            await _db.DeleteFinanceEntryAsync(id);

            return new FinanceResultDto
            {
                Status = FinanceStatus.Success,
                Message = "Eintrag gelöscht."
            };
        }

        private static FinanceResultDto Error(string message)
        {
            return new FinanceResultDto
            {
                Status = FinanceStatus.ValidationError,
                Message = message
            };
        }

        private static FinanceEntryDto ToDto(FinanceEntryEntity e, DateOnly today)
        {
            decimal? remaining = null;
            int? remainingPayments = null;
            DateOnly? nextDue = FinanceCalculator.NextDueDate(e.StartDate, e.PaymentDay, e.IntervalMonths, e.EndDate, today);
            DateOnly? lastDue = null;

            if (e.Kind == FinanceKind.Schuld)
            {
                int paid = FinanceCalculator.PaymentsBefore(e.StartDate, e.PaymentDay, e.IntervalMonths, e.EndDate, today);
                remaining = FinanceCalculator.RemainingAmount(e.TotalAmount, e.Rate, paid);
                remainingPayments = FinanceCalculator.RemainingPayments(remaining, e.Rate);

                // Schuld ist beglichen: kein nächster Zahltag mehr
                if (remaining == 0)
                {
                    nextDue = null;
                }

                // Letzte Rate: nächster Zahltag plus offene Raten minus eins
                if (nextDue.HasValue && remainingPayments.HasValue)
                {
                    lastDue = FinanceCalculator.DueAfterIntervals(nextDue.Value, e.PaymentDay, e.IntervalMonths, remainingPayments.Value - 1);
                }
            }
            else if (e.EndDate.HasValue)
            {
                // Dauerauftrag mit Enddatum: letzter Zahltag vor oder am Enddatum
                lastDue = FinanceCalculator.LastDueOnOrBefore(e.PaymentDay, e.EndDate.Value);
            }

            return new FinanceEntryDto
            {
                Id = e.Id,
                Title = e.Title,
                Kind = e.Kind.ToString(),
                TotalAmount = e.TotalAmount,
                Rate = e.Rate,
                StartDate = e.StartDate,
                PaymentDay = e.PaymentDay,
                IntervalMonths = e.IntervalMonths,
                EndDate = e.EndDate,
                Note = e.Note,
                NextDue = nextDue,
                RemainingAmount = remaining,
                RemainingPayments = remainingPayments,
                LastDue = lastDue
            };
        }
    }
}
