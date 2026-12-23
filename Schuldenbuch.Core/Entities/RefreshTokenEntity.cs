// /*
//  * Copyright (c) 2025 Nico Philipp * Datei: RefreshTokenEntity.cs
//  */

/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 24.12.2026 00:09:23
 * Projekt: Schuldenbuch.Core.Entities
 * Datei: RefreshTokenEntity
*/

namespace Schuldenbuch.Core.Entities
{
    public class RefreshTokenEntity
    {
        public int Id { get; set; }
        public int UserId { get; set; }

        // Nur der SHA-256-Hash des Tokens wird gespeichert, nie der Klartext
        public string TokenHash { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }

        // true bei „Angemeldet bleiben“, dann bekommt auch das Cookie ein Ablaufdatum
        public bool Persistent { get; set; }

        // Gesetzt, sobald das Token gegen ein neues getauscht wurde
        public DateTime? UsedAt { get; set; }

        // Gesetzt bei Abmeldung, Passwortänderung oder Konto-Löschung
        public DateTime? RevokedAt { get; set; }
    }
}