/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 09.07.2026 21:54:25
 * Projekt: Server.Controller
 * Datei: AuthController
 *
 * Beschreibung: Füge hier eine kurze Beschreibung hinzu, was diese Klasse tut.
 */

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Schuldenbuch.Core.DTOs.AuthentificationDtos;
using Schuldenbuch.Core.Extensions;
using Schuldenbuch.Core.Interfaces;
using Schuldenbuch.Core.Services;

namespace Server.Controller.Authentification
{
    public class ChangePasswordRequest
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IJwtTokenGenerator _tokenGenerator;

        public AuthController(IAuthService authService, IJwtTokenGenerator tokenGenerator)
        {
            _authService = authService;
            _tokenGenerator = tokenGenerator;
        }

        // Registrierung ist geschlossen. Zum Anlegen neuer Accounts auf true setzen.
        private const bool RegistrationEnabled = false;

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] LoginRegisterRequest request)
        {
            if (!RegistrationEnabled)
                return StatusCode(403, new {message = "Registrierung ist derzeit deaktiviert."});

            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new {message = "Username und Passwort dürfen nicht leer sein."});

            // Passwortregeln: mindestens 12 Zeichen, höchstens 128, nicht identisch mit dem Username
            if (request.Password.Length < 12)
                return BadRequest(new {message = "Das Passwort muss mindestens 12 Zeichen lang sein."});

            if (request.Password.Length > 128)
                return BadRequest(new {message = "Das Passwort darf höchstens 128 Zeichen lang sein."});

            if (string.Equals(request.Password, request.Username, StringComparison.OrdinalIgnoreCase))
                return BadRequest(new {message = "Das Passwort darf nicht dem Username entsprechen."});

            var user = await _authService.RegisterAsync(request.Username, request.Password);

            if (user == null)
                return Conflict(new {message = "Dieser Username ist bereits vergeben."});

            var token = _tokenGenerator.GenerateToken(user);
            return Ok(new { token, user.Id, user.Username });
        }

        [HttpPost("change-password")]
        [Authorize]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest(new {message = "Altes und neues Passwort dürfen nicht leer sein."});

            if (request.NewPassword.Length < 12)
                return BadRequest(new {message = "Das neue Passwort muss mindestens 12 Zeichen lang sein."});

            if (request.NewPassword.Length > 128)
                return BadRequest(new {message = "Das neue Passwort darf höchstens 128 Zeichen lang sein."});

            if (request.NewPassword == request.CurrentPassword)
                return BadRequest(new {message = "Das neue Passwort muss sich vom alten unterscheiden."});

            var userId = User.GetUserId();
            var ok = await _authService.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword);

            if (!ok)
                return Unauthorized(new {message = "Das aktuelle Passwort ist falsch."});

            return Ok(new {message = "Passwort wurde geändert."});
        }

        [HttpPost("login")]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> Login([FromBody] LoginRegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new {message = "Username und Passwort dürfen nicht leer sein."});

            var user = await _authService.ValidateCredentialsAsync(request.Username, request.Password);

            if (user == null)
                return Unauthorized(new {message = "Username oder Passwort falsch."});

            var token = _tokenGenerator.GenerateToken(user);
            return Ok(new LoginResponse(token, user.Id, user.Username));
        }
    }
}