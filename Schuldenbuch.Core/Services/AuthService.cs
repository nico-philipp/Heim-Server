using Microsoft.AspNetCore.Identity;
using Schuldenbuch.Core.Entities;
using Schuldenbuch.Core.Interfaces;
using System.Security.Cryptography;
using Schuldenbuch.Core.Exceptions;

namespace Schuldenbuch.Core.Services
{
    public class AuthService : IAuthService
    {
        private readonly ISchuldenbuchDatabase _db;
        private readonly PasswordHasher<UserEntity> _hasher;

        public AuthService(ISchuldenbuchDatabase db)
        {
            _db = db;
            _hasher = new PasswordHasher<UserEntity>();
        }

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

        private const int MaxFailedLogins = 5;
        private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

public async Task<UserEntity?> ValidateCredentialsAsync(string username, string password)
{
    var user = await _db.GetUserByUsernameAsync(username);
    if (user == null) { return null; }

            // Gesperrtes Konto: Passwort wird nicht geprüft, Sperre wird gemeldet
            if (user.LockedUntil.HasValue && user.LockedUntil.Value > DateTime.UtcNow)
                throw new AccountLockedException(user.LockedUntil.Value);

            var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);

            if (result == PasswordVerificationResult.Success)
            {
                if (user.FailedLoginCount != 0 || user.LockedUntil != null)
                {
                    user.FailedLoginCount = 0;
                    user.LockedUntil = null;
                    await _db.UpdateUserAsync(user);
                }
                return user;
            }

            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailedLogins)
            {
                user.FailedLoginCount = 0;
                user.LockedUntil = DateTime.UtcNow.Add(LockoutDuration);
                await _db.UpdateUserAsync(user);
                // Der fünfte Fehlversuch meldet die Sperre gleich mit
                throw new AccountLockedException(user.LockedUntil.Value);
            }

            await _db.UpdateUserAsync(user);
            return null;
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

        // Passwort ändern. Gibt null bei Erfolg zurück, sonst die Fehlermeldung.
        public async Task<string?> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
        {
            var user = await _db.GetUserByIdAsync(userId);
            if (user == null) return "Benutzer nicht gefunden.";

            if (_hasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword) != PasswordVerificationResult.Success)
                return "Das aktuelle Passwort ist falsch.";

            // Beim Reset darf das neue Passwort nicht dem bisherigen entsprechen
            if (user.PreviousPasswordHash != null &&
                _hasher.VerifyHashedPassword(user, user.PreviousPasswordHash, newPassword) == PasswordVerificationResult.Success)
                return "Das neue Passwort darf nicht dem bisherigen Passwort entsprechen.";

            user.PasswordHash = _hasher.HashPassword(user, newPassword);
            user.PreviousPasswordHash = null;
            user.TokenVersion++;
            user.MustChangePassword = false;
            user.PasswordResetExpires = null;
            await _db.UpdateUserAsync(user);
            return null;
        }

        // Einmal-Passwort erzeugen. Nur wenn Username und E-Mail zum selben Konto gehören.
        public async Task<(string Email, string TempPassword)?> CreateTemporaryPasswordAsync(string username, string email)
        {
            var user = await _db.GetUserByUsernameAsync(username);
            if (user == null || user.Email == null) return null;

            if (!string.Equals(user.Email, email.Trim(), StringComparison.OrdinalIgnoreCase))
                return null;

            // Den echten Hash nur beim ersten Reset merken, sonst würde das Einmal-Passwort als "alt" gelten
            if (!user.MustChangePassword)
            {
                user.PreviousPasswordHash = user.PasswordHash;
            }

            var tempPassword = GenerateTemporaryPassword();
            user.PasswordHash = _hasher.HashPassword(user, tempPassword);
            user.MustChangePassword = true;
            user.PasswordResetExpires = DateTime.UtcNow.AddMinutes(30);
            user.TokenVersion++;

            await _db.UpdateUserAsync(user);
            return (user.Email, tempPassword);
        }

        // 16 Zeichen ohne leicht verwechselbare Zeichen (0/O, 1/l/I)
        private static string GenerateTemporaryPassword()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789";
            var chars = new char[16];
            for (int i = 0; i < chars.Length; i++)
            {
                chars[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
            }
            return new string(chars);
        }

        public async Task<string?> DeleteAccountAsync(int userId, string currentPassword)
{
    var user = await _db.GetUserByIdAsync(userId);
    if (user == null) return "Benutzer nicht gefunden.";

    if (_hasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword) != PasswordVerificationResult.Success)
        return "Das aktuelle Passwort ist falsch.";

    await _db.DeleteUserAsync(userId);
    return null;
}
    }
}
