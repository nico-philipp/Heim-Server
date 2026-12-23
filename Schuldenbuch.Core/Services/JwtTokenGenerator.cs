using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Schuldenbuch.Core.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Schuldenbuch.Core.Services
{
    public interface IJwtTokenGenerator
    {
        string GenerateToken(UserEntity user, bool restricted = false);
    }

    public class JwtTokenGenerator : IJwtTokenGenerator
    {
        private readonly string _secret;

        public JwtTokenGenerator(IConfiguration config)
        {
            _secret = config["Jwt:Secret"]
                ?? throw new InvalidOperationException("Jwt:Secret fehlt in appsettings.json");
        }

        public string GenerateToken(UserEntity user, bool restricted = false)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                // Versionsnummer: Stimmt sie nach einer Passwort-Änderung nicht mehr, ist das Token ungültig
                new Claim("tv", user.TokenVersion.ToString())
            };

            // Eingeschränkt nach Login mit Einmal-Passwort: nur Passwortänderung, 15 Minuten gültig
            if (restricted)
            {
                claims.Add(new Claim("scope", "pwchange"));
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                claims: claims,
                expires: restricted ? DateTime.UtcNow.AddMinutes(15) : DateTime.UtcNow.AddDays(7),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}