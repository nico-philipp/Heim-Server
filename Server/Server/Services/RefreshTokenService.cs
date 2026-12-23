/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 24.12.2026 00:11:34
 * Projekt: Server.Services
 * Datei: RefreshTokenService
 *
 * Beschreibung: Füge hier eine kurze Beschreibung hinzu, was diese Klasse tut.
 */

using Microsoft.EntityFrameworkCore;
using Schuldenbuch.Core.Entities;
using Server.Database;
using System.Security.Cryptography;
using System.Text;

namespace Server.Services
{
    public class RefreshTokenService
    {
        public const string CookieName = "fm_refresh";
        private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

        private readonly SchuldenbuchContext _db;

        public RefreshTokenService(SchuldenbuchContext db)
        {
            _db = db;
        }

        // Neues Token bei Login oder Registrierung. Gibt den Klartext zurück, gespeichert wird nur der Hash.
        public async Task<string> IssueAsync(int userId, bool persistent)
        {
            var raw = CreateRawToken();

            _db.RefreshTokens.Add(new RefreshTokenEntity
            {
                UserId = userId,
                TokenHash = Hash(raw),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.Add(Lifetime),
                Persistent = persistent
            });

            await _db.SaveChangesAsync();
            return raw;
        }

        // Tauscht ein gültiges Token gegen ein neues. Liefert null, wenn das Token nicht mehr gilt.
        public async Task<(string Raw, UserEntity User, bool Persistent)?> RotateAsync(string raw)
        {
            var token = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == Hash(raw));
            if (token == null) return null;

            // Schon einmal benutzt: Das Token wurde kopiert. Alle Sitzungen dieses Kontos beenden.
            if (token.UsedAt != null)
            {
                await RevokeAllAsync(token.UserId);
                return null;
            }

            if (token.RevokedAt != null || token.ExpiresAt < DateTime.UtcNow)
                return null;

            var user = await _db.Users.FindAsync(token.UserId);

            // Während einer Pflicht-Passwortänderung gibt es keine volle Sitzung
            if (user == null || user.MustChangePassword)
            {
                token.RevokedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                return null;
            }

            token.UsedAt = DateTime.UtcNow;

            var newRaw = CreateRawToken();
            _db.RefreshTokens.Add(new RefreshTokenEntity
            {
                UserId = token.UserId,
                TokenHash = Hash(newRaw),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.Add(Lifetime), // gleitend: jede Nutzung verlängert
                Persistent = token.Persistent
            });

            await _db.SaveChangesAsync();
            return (newRaw, user, token.Persistent);
        }

        // Einzelnes Token widerrufen (Logout)
        public async Task RevokeAsync(string raw)
        {
            var token = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == Hash(raw));
            if (token != null && token.RevokedAt == null)
            {
                token.RevokedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }
        }

        // Alle Sitzungen eines Kontos beenden (Passwortänderung, Reuse-Erkennung)
        public async Task RevokeAllAsync(int userId)
        {
            await _db.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow));
        }

        private static string CreateRawToken() =>
            Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');

        private static string Hash(string raw) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    }
}