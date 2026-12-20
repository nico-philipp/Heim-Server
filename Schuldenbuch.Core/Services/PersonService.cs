using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Schuldenbuch.Core.Entities;
using Schuldenbuch.Core.Interfaces;
using Schuldenbuch.Core.DTOs.PersonDtos;
using Schuldenbuch.Core.DTOs.DebtDtos;

namespace Schuldenbuch.Core.Services
{
    public class PersonService : IPersonService
    {
        private readonly ISchuldenbuchDatabase _db;

        public PersonService(ISchuldenbuchDatabase db)
        {
            _db = db;
        }


        public async Task<AddPersonResultDto> AddPersonAsync(AddPersonDto dto, int userId)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
            {
                return new AddPersonResultDto
                {
                    Status = AddPersonStatus.ValidationError,
                    Message = "Name darf nicht leer sein."
                };
            }

            if (string.IsNullOrWhiteSpace(dto.Street))
            {
                return new AddPersonResultDto
                {
                    Status = AddPersonStatus.ValidationError,
                    Message = "Straße darf nicht leer sein."
                };
            }

            if (string.IsNullOrWhiteSpace(dto.ZipCode))
            {
                return new AddPersonResultDto
                {
                    Status = AddPersonStatus.ValidationError,
                    Message = "PLZ darf nicht leer sein."
                };
            }

            if (string.IsNullOrWhiteSpace(dto.City))
            {
                return new AddPersonResultDto
                {
                    Status = AddPersonStatus.ValidationError,
                    Message = "Ort darf nicht leer sein."
                };
            }

            var person = new PersonEntity
            {
                Name = dto.Name,
                Street = dto.Street,
                ZipCode = dto.ZipCode,
                City = dto.City,
                UserId = userId
            };

            await _db.AddPersonAsync(person);

            return new AddPersonResultDto
            {
                Status = AddPersonStatus.Success,
                Id = person.Id,
                Message = $"Person erfolgreich mit der ID {person.Id} gespeichert."
            };
        }


        public async Task<DeletePersonResultDto> DeletePersonAsync(int id, int userId)
        {
            var person = await _db.GetOwnedPersonAsync(id, userId);

            if (person == null)
            {
                return new DeletePersonResultDto
                {
                    Status = DTOs.PersonDtos.DeleteStatus.NotFound,
                    Message = $"Person mit ID {id} nicht gefunden."
                };
            }

            await _db.DeletePersonAsync(id);

            return new DeletePersonResultDto
            {
                Status = DTOs.PersonDtos.DeleteStatus.Success,
                Message = $"Person {person.Name} gelöscht."
            };
        }


        public async Task<GetPersonResultDto?> GetPersonAsync(int id, int userId)
        {
            var entity = await _db.GetOwnedPersonAsync(id, userId);

            if (entity == null)
            {
                return new GetPersonResultDto
                {
                    Status = GetPersonStatus.NotFound,
                    Message = $"Person mit ID {id} nicht gefunden."
                };
            }

            var debts = await _db.GetDebtsForPersonAsync(id);

            decimal amount = debts.Sum(d => d.Amount);

            var dto = new GetPersonDto
            {
                Name = entity.Name,
                Street = entity.Street,
                ZipCode = entity.ZipCode,
                City = entity.City,
                Amount = amount,
                Debts = debts.Select(d => new DebtListItemDto
                {
                    Id = d.Id,
                    PersonId = d.PersonId,
                    Amount = d.Amount,
                    Reason = d.Reason,
                    Date = d.Date
                }).ToList()
            };

            return new GetPersonResultDto
            {
                Status = GetPersonStatus.Success,
                Message = "Gefunden",
                Person = dto
            };
        }


        public async Task<List<PersonListItemDto>> GetAllPersonsAsync(int userId)
        {
            var entities = await _db.GetAllPersonsAsync(userId);
            var result = new List<PersonListItemDto>();

            foreach (var p in entities)
            {
                var debts = await _db.GetDebtsForPersonAsync(p.Id);

                result.Add(new PersonListItemDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Street = p.Street,
                    ZipCode = p.ZipCode,
                    City = p.City,
                    Amount = debts.Sum(d => d.Amount)
                });
            }

            return result;
        }
    }
}
