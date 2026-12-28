/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 20.06.2026 02:25:13
 * Projekt: Server.Database
 * Datei: PostgreDatabase
 *
 * Beschreibung: Füge hier eine kurze Beschreibung hinzu, was diese Klasse tut.
 */

using Schuldenbuch.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Schuldenbuch.Core.Interfaces;

namespace Server.Database
{
    /// <summary>
    /// /////////////////////////////////////////
    /// </summary>
    public class SchuldenbuchRepository : ISchuldenbuchDatabase
    {
        private readonly SchuldenbuchContext _context;

        public SchuldenbuchRepository(SchuldenbuchContext context)
        {
            _context = context;
        }

        public async Task AddPersonAsync(PersonEntity person)      // Methode zum Hinzufügen einer Person zur Datenbank
        {
            await _context.AddAsync(person);
            await _context.SaveChangesAsync();
        }

        public async Task AddDebtAsync(DebtEntity debt)            // Methode zum Hinzufügen einer Schuld zur Datenbank
        {
            await _context.AddAsync(debt);
            await _context.SaveChangesAsync();
        }

        public async Task<PersonEntity?> GetPersonAsync(int id)           // Methode zum Abrufen einer Person anhand ihrer ID aus der Datenbank
        {

            return await _context.Persons.FindAsync(id);
        }

        public async Task<PersonEntity?> GetOwnedPersonAsync(int id, int userId)
        {
            return await _context.Persons
                .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);
        }

        public async Task<DebtEntity?> GetOwnedDebtAsync(int id, int userId)
        {
            return await _context.Debts
                .Include(d => d.Person)
                .FirstOrDefaultAsync(d => d.Id == id && d.Person!.UserId == userId);
        }

                public async Task AddFinanceEntryAsync(FinanceEntryEntity entry)
        {
            await _context.FinanceEntries.AddAsync(entry);
            await _context.SaveChangesAsync();
        }

        public async Task<List<FinanceEntryEntity>> GetFinanceEntriesAsync(int userId)
        {
            return await _context.FinanceEntries
                .Where(f => f.UserId == userId)
                .ToListAsync();
        }

        public async Task<FinanceEntryEntity?> GetOwnedFinanceEntryAsync(int id, int userId)
        {
            return await _context.FinanceEntries
                .FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId);
        }

        public async Task DeleteFinanceEntryAsync(int id)
        {
            var entry = await _context.FinanceEntries.FindAsync(id);
            if (entry != null)
            {
                _context.FinanceEntries.Remove(entry);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<DebtEntity>> GetDebtsForPersonAsync(int personId)                 // Methode zum Abrufen aller Schulden einer Person anhand ihrer ID aus der Datenbank
        {
            return await _context.Debts.Where(d => d.PersonId == personId).ToListAsync();
        }

        public async Task DeletePersonAsync(int id)                // Methode zum Löschen einer Person und aller zugehörigen Schulden aus der Datenbank anhand ihrer ID
        {
            var person = await GetPersonAsync(id);
            if (person != null)
            {
                var debs = _context.Debts.Where(d => d.PersonId == id);
                _context.Debts.RemoveRange(debs);

                _context.Remove(person);

                await _context.SaveChangesAsync();
            }
        }

        public async Task DeleteDebtAsync(int id)          // Methode zum Löschen einer Schuld aus der Datenbank anhand ihrer ID
        {
            var debt = _context.Debts.Find(id);
            if (debt != null)
            {
                _context.Remove(debt);

                await _context.SaveChangesAsync();
            }

        }

        public async Task<List<PersonEntity>> GetAllPersonsAsync(int userId)           // Methode zum Abrufen aller Personen aus der Datenbank
        {
            return await _context.Persons
                .Where(p => p.UserId == userId)
                .ToListAsync();
        }


        public async Task<DebtEntity?> GetDebtAsync(int id)                   // Methode zum Abrufen einer Schuld anhand ihrer ID aus der Datenbank
        {
            return await _context.Debts.FindAsync(id);
        }


        public async Task UpdateDebtAsync(DebtEntity debt)          // Methode zum Aktualisieren einer Schuld in der Datenbank
        {
            var existingDebt = await _context.Debts.FindAsync(debt.Id);
            if (existingDebt != null)
            {
                existingDebt.Amount = debt.Amount;
                existingDebt.Date = debt.Date;
                await _context.SaveChangesAsync();
            }


        }

        public async Task<UserEntity?> GetUserByIdAsync(int id)
        {
            return await _context.Users.FindAsync(id);
        }

        public async Task UpdateUserAsync(UserEntity user)
{
    var existing = await _context.Users.FindAsync(user.Id);
    if (existing != null)
    {
        existing.PasswordHash = user.PasswordHash;
        existing.PreviousPasswordHash = user.PreviousPasswordHash;
        existing.TokenVersion = user.TokenVersion;
        existing.Email = user.Email;
        existing.MustChangePassword = user.MustChangePassword;
        existing.PasswordResetExpires = user.PasswordResetExpires;
        existing.FailedLoginCount = user.FailedLoginCount;
        existing.LockedUntil = user.LockedUntil;
        await _context.SaveChangesAsync();
    }
}

        public async Task<UserEntity?> GetUserByUsernameAsync(string username) // Methode zum Abrufen des Users anhand des Usernamens
        {
            return await _context.Users.FirstOrDefaultAsync(x => x.Username == username);
        }

        public async Task AddUserAsync(UserEntity user) //Methode zum Hinzufügen eines Users
        {
            await _context.AddAsync(user);
            await _context.SaveChangesAsync();
        }

        public async Task<UserEntity?> GetUserByEmailAsync(string email)
{
    return await _context.Users.FirstOrDefaultAsync(x => x.Email == email);
}

        public async Task DeleteUserAsync(int id)
{
    var user = await _context.Users.FindAsync(id);
    if (user != null)
    {
        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
    }
}
    }
}
