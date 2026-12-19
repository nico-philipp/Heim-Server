using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Globalization;
using Schuldenbuch.Core.Interfaces;
using Schuldenbuch.Core.DTOs.DebtDtos;

namespace Schuldenbuch.Core.Services
{
    public class DebtService : IDebtService
    {
        private readonly ISchuldenbuchDatabase _db;

        public DebtService(ISchuldenbuchDatabase db)
        {
            _db = db;
        }


        public async Task<AddDebtStatusDto> AddDebtAsync(AddDebtDto dto, int userId)
        {
            if (string.IsNullOrWhiteSpace(dto.Amount))
            {
                return new AddDebtStatusDto
                {
                    Status = DebtStatus.ValidationError,
                    Message = "Betrag darf nicht leer sein."
                };
            }

            if (string.IsNullOrWhiteSpace(dto.Description))
            {
                return new AddDebtStatusDto
                {
                    Status = DebtStatus.ValidationError,
                    Message = "Beschreibung darf nicht leer sein."
                };
            }

            if (!decimal.TryParse(dto.Amount, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsedAmount))
            {
                return new AddDebtStatusDto
                {
                    Status = DebtStatus.ValidationError,
                    Message = "Betrag ist ungültig."
                };
            }

            if (parsedAmount <= 0)
            {
                return new AddDebtStatusDto
                {
                    Status = DebtStatus.ValidationError,
                    Message = "Betrag muss größer als 0 sein."
                };
            }

            try
            {
                // Nur Personen des eingeloggten Users kommen in Frage
                var person = await _db.GetOwnedPersonAsync(dto.PersonId, userId);

                if (person == null)
                {
                    return new AddDebtStatusDto
                    {
                        Status = DebtStatus.IdNotFound,
                        Message = $"Keine Person mit ID {dto.PersonId} gefunden."
                    };
                }

                var debt = new Schuldenbuch.Core.Entities.DebtEntity
                {
                    PersonId = person.Id,
                    Person = person,
                    Amount = parsedAmount,
                    Reason = dto.Description,
                    Date = DateTime.UtcNow,
                    PaidDate = null
                };

                await _db.AddDebtAsync(debt);

                return new AddDebtStatusDto
                {
                    Status = DebtStatus.Success,
                    Message = $"Schulden mit ID {debt.Id} gespeichert."
                };
            }
            catch (Exception ex)
            {
                // Echte Fehler nicht als "nicht gefunden" maskieren, sondern an den Controller weiterreichen (500)
                Console.Error.WriteLine($"Fehler in AddDebtAsync: {ex.Message}");
                throw;
            }
        }


        public async Task<DeleteDebtResultDto> DeleteDebtAsync(int id, int userId)
        {
            var debt = await _db.GetOwnedDebtAsync(id, userId);

            if (debt == null)
            {
                return new DeleteDebtResultDto
                {
                    Status = DeleteStatus.NotFound,
                    Message = $"Keine Schuld mit der Id {id} gefunden."
                };
            }

            await _db.DeleteDebtAsync(id);

            return new DeleteDebtResultDto
            {
                Status = DeleteStatus.Success,
                Message = "Löschung erfolgreich"
            };
        }


        public async Task<UpdateDebtResultDto> UpdateDebtAsync(int id, string amount, int userId)
        {
            if (string.IsNullOrWhiteSpace(amount))
            {
                return new UpdateDebtResultDto
                {
                    Status = UpdateStatus.ValidationError,
                    Message = "Betrag darf nicht leer sein."
                };
            }

            if (!decimal.TryParse(amount, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsedAmount))
            {
                return new UpdateDebtResultDto
                {
                    Status = UpdateStatus.ValidationError,
                    Message = "Betrag ist ungültig."
                };
            }

            var debt = await _db.GetOwnedDebtAsync(id, userId);

            if (debt == null)
            {
                return new UpdateDebtResultDto
                {
                    Status = UpdateStatus.Failed,
                    Message = "Die zu aktualisierende Schuld wurde nicht gefunden."
                };
            }

            decimal newAmount = debt.Amount + parsedAmount;

            if (newAmount <= 0)
            {
                await _db.DeleteDebtAsync(id);

                return new UpdateDebtResultDto
                {
                    Id = id,
                    Amount = "0",
                    Status = UpdateStatus.Success,
                    Message = "Der Eintrag wurde abbezahlt."
                };
            }

            debt.Amount = newAmount;
            await _db.UpdateDebtAsync(debt);

            return new UpdateDebtResultDto
            {
                Id = id,
                Amount = debt.Amount.ToString(CultureInfo.InvariantCulture),
                Status = UpdateStatus.Success,
                Message = $"Schuld mit ID {id} erfolgreich aktualisiert."
            };
        }
    }
}
