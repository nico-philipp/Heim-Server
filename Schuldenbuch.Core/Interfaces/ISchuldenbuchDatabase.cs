using Schuldenbuch.Core.DTOs.DebtDtos;
using Schuldenbuch.Core.DTOs.PersonDtos;
using Schuldenbuch.Core.Entities;


namespace Schuldenbuch.Core.Interfaces
{
    public interface ISchuldenbuchDatabase
    {
        // Personen-Operationen
        Task AddPersonAsync(PersonEntity person);
        Task<PersonEntity?> GetPersonAsync(int id);
        Task<PersonEntity?> GetOwnedPersonAsync(int id, int userId);
        Task<List<PersonEntity>> GetAllPersonsAsync(int userId);
        Task DeletePersonAsync(int personId);


        // Schulden-Operationen
        Task AddDebtAsync(DebtEntity debt);
        Task<List<DebtEntity>> GetDebtsForPersonAsync(int personId);
        Task<DebtEntity?> GetDebtAsync(int id);
        Task<DebtEntity?> GetOwnedDebtAsync(int id, int userId);
        Task DeleteDebtAsync(int id);

        Task UpdateDebtAsync(DebtEntity debt);

        // User-Operationen
        Task<UserEntity?> GetUserByUsernameAsync(string userName);
        Task<UserEntity?> GetUserByEmailAsync(string email);
        Task<UserEntity?> GetUserByIdAsync(int id);
        Task UpdateUserAsync(UserEntity user);
                // Finanzen
        Task AddFinanceEntryAsync(FinanceEntryEntity entry);
        Task<List<FinanceEntryEntity>> GetFinanceEntriesAsync(int userId);
        Task<FinanceEntryEntity?> GetOwnedFinanceEntryAsync(int id, int userId);
        Task DeleteFinanceEntryAsync(int id);
        Task AddUserAsync(UserEntity user);
        Task DeleteUserAsync(int id);
    }
}
