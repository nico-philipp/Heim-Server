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

        Task<string?> ChangePasswordAsync(int userId, string currentPassword, string newPassword);
Task<(string Email, string TempPassword)?> CreateTemporaryPasswordAsync(string username, string email);
    }
}