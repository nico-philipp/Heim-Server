using Schuldenbuch.Core.DTOs.PersonDtos;

namespace Schuldenbuch.Core.Interfaces
{
    public interface IPersonService
    {
        Task<AddPersonResultDto> AddPersonAsync(AddPersonDto dto, int userId);

        Task<DeletePersonResultDto> DeletePersonAsync(int id, int userId);

        Task<GetPersonResultDto?> GetPersonAsync(int id, int userId);

        Task<List<PersonListItemDto>> GetAllPersonsAsync(int userId);
    }
}
