using Schuldenbuch.Core.Entities;

namespace Schuldenbuch.Core.Interfaces
{
    public record RegisterResult(UserEntity? User, string? Error);

    public interface IAuthService
    {
        Task<RegisterResult> RegisterAsync(string username, string password, string email, string privacyVersion);
        Task<UserEntity?> ValidateCredentialsAsync(string username, string password);
        Task<string?> ChangePasswordAsync(int userId, string currentPassword, string newPassword);
        Task<(string Email, string TempPassword)?> CreateTemporaryPasswordAsync(string username, string email);
        Task<string?> ChangeEmailAsync(int userId, string currentPassword, string newEmail);
        Task<string?> GetEmailAsync(int userId);
        Task<string?> DeleteAccountAsync(int userId, string currentPassword);
        
    }
}