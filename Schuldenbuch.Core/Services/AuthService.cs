using Microsoft.AspNetCore.Identity;
using Schuldenbuch.Core.Entities;
using Schuldenbuch.Core.Interfaces;
using System.Security.Cryptography;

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

        // Passwort ändern: altes Passwort muss stimmen. Danach ist ein Einmal-Passwort verbraucht.
        public async Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
        {
            var user = await _db.GetUserByIdAsync(userId);
            if (user == null) { return false; }

            var check = _hasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword);
            if (check != PasswordVerificationResult.Success) { return false; }

            user.PasswordHash = _hasher.HashPassword(user, newPassword);
            user.TokenVersion++;
            user.MustChangePassword = false;
            user.PasswordResetExpires = null;
            await _db.UpdateUserAsync(user);
            return true;
        }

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

        // Erzeugt ein Einmal-Passwort. Gibt null zurück, wenn die Adresse unbekannt ist.
        public async Task<(string Email, string TempPassword)?> CreateTemporaryPasswordAsync(string email)
        {
            var user = await _db.GetUserByEmailAsync(email.Trim().ToLowerInvariant());
            if (user == null) return null;

            var tempPassword = GenerateTemporaryPassword();
            user.PasswordHash = _hasher.HashPassword(user, tempPassword);
            user.MustChangePassword = true;
            user.PasswordResetExpires = DateTime.UtcNow.AddMinutes(30);
            user.TokenVersion++; // alle bestehenden Sitzungen werden ungültig

            await _db.UpdateUserAsync(user);
            return (user.Email!, tempPassword);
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
    }
}