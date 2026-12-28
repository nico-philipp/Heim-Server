using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Schuldenbuch.Core.DTOs.AuthentificationDtos;
using Schuldenbuch.Core.Extensions;
using Schuldenbuch.Core.Interfaces;
using Schuldenbuch.Core.Services;
using Server.Services;
using Schuldenbuch.Core.Entities;
using Schuldenbuch.Core.Exceptions;

namespace Server.Controller.Authentification
{
    public class ChangePasswordRequest
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    public class ChangeEmailRequest
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewEmail { get; set; } = string.Empty;
    }

    public class ForgotPasswordRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class DeleteAccountRequest
    {
        public string CurrentPassword { get; set; } = string.Empty;
    }

    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IJwtTokenGenerator _tokenGenerator;
        private readonly IMailService _mailService;
        private readonly RefreshTokenService _refreshTokens;

        public AuthController(
            IAuthService authService,
            IJwtTokenGenerator tokenGenerator,
            IMailService mailService,
            RefreshTokenService refreshTokens)
        {
            _authService = authService;
            _tokenGenerator = tokenGenerator;
            _mailService = mailService;
            _refreshTokens = refreshTokens;
        }

        // Registrierung. Auf false setzen, um neue Accounts zu sperren.
        private const bool RegistrationEnabled = true;

        // Fassung der Datenschutzerklärung, der zugestimmt wird. Bei Änderungen hochzählen.
        private const string PrivacyVersion = "2026-12-22";

        private static bool IsValidEmail(string? email) =>
            !string.IsNullOrWhiteSpace(email)
            && email.Length <= 254
            && System.Net.Mail.MailAddress.TryCreate(email.Trim(), out _);

        // Cookie nur für die Auth-Endpunkte, nicht lesbar für JavaScript, nur über HTTPS
        private static CookieOptions RefreshCookieOptions(DateTimeOffset? expires = null) => new()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/api/Auth",
            Expires = expires
        };

        private void SetRefreshCookie(string raw, bool persistent) =>
            Response.Cookies.Append(
                RefreshTokenService.CookieName,
                raw,
                RefreshCookieOptions(persistent ? DateTimeOffset.UtcNow.AddDays(30) : null));

        private void ClearRefreshCookie() =>
            Response.Cookies.Delete(RefreshTokenService.CookieName, RefreshCookieOptions());

        [HttpPost("register")]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (!RegistrationEnabled)
                return StatusCode(403, new { message = "Registrierung ist derzeit deaktiviert." });

            if (!request.ConsentAccepted)
                return BadRequest(new { message = "Bitte stimme der Datenschutzerklärung zu." });

            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Username und Passwort dürfen nicht leer sein." });

            if (!IsValidEmail(request.Email))
                return BadRequest(new { message = "Bitte gib eine gültige E-Mail-Adresse an." });

            if (request.Password.Length < 12)
                return BadRequest(new { message = "Das Passwort muss mindestens 12 Zeichen lang sein." });

            if (request.Password.Length > 128)
                return BadRequest(new { message = "Das Passwort darf höchstens 128 Zeichen lang sein." });

            if (string.Equals(request.Password, request.Username, StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { message = "Das Passwort darf nicht dem Username entsprechen." });

            var result = await _authService.RegisterAsync(request.Username, request.Password, request.Email, PrivacyVersion);

            if (result.User == null)
                return Conflict(new { message = result.Error });

            var raw = await _refreshTokens.IssueAsync(result.User.Id, request.RememberMe);
            SetRefreshCookie(raw, request.RememberMe);

            var token = _tokenGenerator.GenerateToken(result.User);
            return Ok(new { token, result.User.Id, result.User.Username });
        }

        [HttpPost("login")]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> Login([FromBody] LoginRegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Username und Passwort dürfen nicht leer sein." });

            UserEntity? user;
            try
            {
                user = await _authService.ValidateCredentialsAsync(request.Username, request.Password);
            }
            catch (AccountLockedException ex)
            {
                var remaining = ex.LockedUntil - DateTime.UtcNow;
                var seconds = Math.Max(1, (int)Math.Ceiling(remaining.TotalSeconds));
                var minutes = Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes));

                Response.Headers["Retry-After"] = seconds.ToString();

                var text = $"Zu viele Fehlversuche. Dein Konto ist für {minutes} Minuten gesperrt.";
                return StatusCode(429, new { message = text, detail = text, locked = true });
            }

            if (user == null)
                return Unauthorized(new { message = "Username oder Passwort falsch." });

            // Einmal-Passwort: nur eingeschränktes Token, kein Refresh-Cookie
            if (user.MustChangePassword)
            {
                if (user.PasswordResetExpires == null || user.PasswordResetExpires < DateTime.UtcNow)
                    return Unauthorized(new { message = "Das Einmal-Passwort ist abgelaufen. Bitte fordere ein neues an." });

                var restrictedToken = _tokenGenerator.GenerateToken(user, restricted: true);
                return Ok(new LoginResponse(restrictedToken, user.Id, user.Username, true));
            }

            var raw = await _refreshTokens.IssueAsync(user.Id, request.RememberMe);
            SetRefreshCookie(raw, request.RememberMe);

            var token = _tokenGenerator.GenerateToken(user);
            return Ok(new LoginResponse(token, user.Id, user.Username));
        }

        // Neues Access-Token über das Refresh-Cookie. Kein Rate-Limit, da die App das regelmäßig braucht.
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh()
        {
            if (!Request.Cookies.TryGetValue(RefreshTokenService.CookieName, out var raw) || string.IsNullOrEmpty(raw))
                return Unauthorized(new { message = "Keine aktive Sitzung." });

            var result = await _refreshTokens.RotateAsync(raw);

            if (result == null)
            {
                ClearRefreshCookie();
                return Unauthorized(new { message = "Sitzung abgelaufen. Bitte melde dich erneut an." });
            }

            var (newRaw, user, persistent) = result.Value;
            SetRefreshCookie(newRaw, persistent);

            var token = _tokenGenerator.GenerateToken(user);
            return Ok(new LoginResponse(token, user.Id, user.Username));
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            if (Request.Cookies.TryGetValue(RefreshTokenService.CookieName, out var raw) && !string.IsNullOrEmpty(raw))
                await _refreshTokens.RevokeAsync(raw);

            ClearRefreshCookie();
            return Ok(new { message = "Abgemeldet." });
        }

        [HttpPost("change-password")]
        [Authorize]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest(new { message = "Altes und neues Passwort dürfen nicht leer sein." });

            if (request.NewPassword.Length < 12)
                return BadRequest(new { message = "Das neue Passwort muss mindestens 12 Zeichen lang sein." });

            if (request.NewPassword.Length > 128)
                return BadRequest(new { message = "Das neue Passwort darf höchstens 128 Zeichen lang sein." });

            if (request.NewPassword == request.CurrentPassword)
                return BadRequest(new { message = "Das neue Passwort muss sich vom alten unterscheiden." });

            var userId = User.GetUserId();
            var error = await _authService.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword);

            if (error != null)
                return BadRequest(new { message = error });

            // Alle anderen Sitzungen beenden
            await _refreshTokens.RevokeAllAsync(userId);
            ClearRefreshCookie();

            return Ok(new { message = "Passwort wurde geändert." });
        }

        [HttpPost("change-email")]
        [Authorize]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> ChangeEmail([FromBody] ChangeEmailRequest request)
        {
            if (!IsValidEmail(request.NewEmail))
                return BadRequest(new { message = "Bitte gib eine gültige E-Mail-Adresse an." });

            if (string.IsNullOrWhiteSpace(request.CurrentPassword))
                return BadRequest(new { message = "Bitte gib dein aktuelles Passwort ein." });

            var error = await _authService.ChangeEmailAsync(User.GetUserId(), request.CurrentPassword, request.NewEmail);

            if (error != null)
                return BadRequest(new { message = error });

            return Ok(new { message = "E-Mail-Adresse wurde gespeichert." });
        }

        [HttpGet("email")]
        [Authorize]
        public async Task<IActionResult> GetEmail()
        {
            var email = await _authService.GetEmailAsync(User.GetUserId());
            return Ok(new { email });
        }

        // Antwort ist immer gleich, damit niemand herausfinden kann, welche Konten existieren
        [HttpPost("forgot-password")]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            const string message = "Falls Username und E-Mail zusammenpassen, wurde eine E-Mail mit einem Einmal-Passwort verschickt.";

            if (string.IsNullOrWhiteSpace(request.Username) || !IsValidEmail(request.Email))
                return Ok(new { message });

            var result = await _authService.CreateTemporaryPasswordAsync(request.Username, request.Email);

            if (result != null)
            {
                var (email, tempPassword) = result.Value;
                var body =
                    "Hallo,\n\n" +
                    $"dein Einmal-Passwort lautet: {tempPassword}\n\n" +
                    "Es ist 30 Minuten gültig. Nach dem Login musst du direkt ein neues Passwort festlegen.\n\n" +
                    "Falls du das nicht angefordert hast, kannst du diese Mail ignorieren.";

                await _mailService.SendAsync(email, "Dein Einmal-Passwort", body);
            }

            return Ok(new { message });
        }

        [HttpPost("delete-account")]
        [Authorize]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> DeleteAccount([FromBody] DeleteAccountRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword))
                return BadRequest(new { message = "Bitte gib dein aktuelles Passwort ein." });

            var error = await _authService.DeleteAccountAsync(User.GetUserId(), request.CurrentPassword);

            if (error != null)
                return BadRequest(new { message = error });

            // Refresh-Tokens werden durch die Datenbank mit dem Konto gelöscht
            ClearRefreshCookie();

            return Ok(new { message = "Dein Konto wurde gelöscht." });
        }
    }
}
