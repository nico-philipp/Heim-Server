// /*
//  * Copyright (c) 2025 Nico Philipp * Datei: AccountLockedException.cs
//  */

/*
 * Copyright (c) 2026 Nico Philipp
 * Datum: 28.12.2026 23:26:13
 * Projekt: Schuldenbuch.Core.Exceptions
 * Datei: AccountLockedException
 *
 * Beschreibung: Füge hier eine kurze Beschreibung hinzu, was diese Klasse tut.
 */

using System;

namespace Schuldenbuch.Core.Exceptions
{
    public class AccountLockedException : Exception
    {
        public DateTime LockedUntil { get; }

        public AccountLockedException(DateTime lockedUntil)
            : base("Konto gesperrt.")
        {
            LockedUntil = lockedUntil;
        }
    }
}