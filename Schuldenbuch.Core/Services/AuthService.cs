// /*
//  * Copyright (c) 2025 Nico Philipp * Datei: AuthService.cs
//  */

/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 09.07.2026 21:19:01
 * Projekt: Schuldenbuch.Core.Services
 * Datei: AuthService
 *
 * Beschreibung: Füge hier eine kurze Beschreibung hinzu, was diese Klasse tut.
 */

using Microsoft.AspNetCore.Identity;
using Schuldenbuch.Core.Entities;
using Schuldenbuch.Core.Interfaces;


namespace Schuldenbuch.Core.Services
{
    /// <summary>
    /// /////////////////////////////////////////
    /// </summary>
    public class AuthService : IAuthService
    {

        private readonly ISchuldenbuchDatabase _db;
        private readonly PasswordHasher<UserEntity> _hasher;

        public AuthService(ISchuldenbuchDatabase db)
        {
            _db = db;
            _hasher = new PasswordHasher<UserEntity>();
        }

        //Neuen User Registrieren
        public async Task<RegisterResult> RegisterAsync(string username, string password, string email, string privacyVersion)
{
    if (await _db.GetUserByUsernameAsync(username) != null)
        return new RegisterResult(null, "Dieser Username ist bereits vergeben.");

    var normalizedEmail = email.Trim().ToLowerInvariant();
    if (await _db.GetUserByEmailAsync(normalizedEmail) != null)
        return new RegisterResult(null, "Diese E-Mail-Adresse ist bereits registriert.");

    var user = new UserEntity
    {
        Username = username,
        Email = normalizedEmail,
        ConsentAcceptedAt = DateTime.UtcNow,
        PrivacyVersion = privacyVersion
    };
    user.PasswordHash = _hasher.HashPassword(user, password);

    await _db.AddUserAsync(user);
    return new RegisterResult(user, null);
}

        // Passwort ändern: altes Passwort muss stimmen
        public async Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
        {
            var user = await _db.GetUserByIdAsync(userId);
            if (user == null) { return false; }

            var check = _hasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword);
            if (check != PasswordVerificationResult.Success) { return false; }

            user.PasswordHash = _hasher.HashPassword(user, newPassword);
            user.TokenVersion++;
            await _db.UpdateUserAsync(user);
            return true;
        }

        //LogIn prüfen
        public async Task<UserEntity?> ValidateCredentialsAsync(string username, string password)
        {
            var user = await _db.GetUserByUsernameAsync(username);
            if (user == null) { return null; }

            var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
            return result == PasswordVerificationResult.Success ? user : null;
        }

        public async Task<string?> ChangeEmailAsync(int userId, string currentPassword, string newEmail)
{
    var user = await _db.GetUserByIdAsync(userId);
    if (user == null) return "Benutzer nicht gefunden.";

    if (_hasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword) != PasswordVerificationResult.Success)
        return "Das aktuelle Passwort ist falsch.";

    var normalizedEmail = newEmail.Trim().ToLowerInvariant();
    var existing = await _db.GetUserByEmailAsync(normalizedEmail);
    if (existing != null && existing.Id != userId)
        return "Diese E-Mail-Adresse ist bereits registriert.";

    user.Email = normalizedEmail;
    await _db.UpdateUserAsync(user);
    return null;
}

        public async Task<string?> GetEmailAsync(int userId)
{
    var user = await _db.GetUserByIdAsync(userId);
    return user?.Email;
}
    }
}