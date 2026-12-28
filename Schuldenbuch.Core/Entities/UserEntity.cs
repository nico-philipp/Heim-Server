namespace Schuldenbuch.Core.Entities
{
    public class UserEntity
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        // Hash des Passworts vor dem Reset, damit das neue Passwort nicht das alte sein darf
public string? PreviousPasswordHash { get; set; }

        // Wird bei jeder Passwort-Änderung erhöht. Alte Tokens mit der alten Nummer werden abgelehnt.
        public int TokenVersion { get; set; } = 0;

        // E-Mail für den Passwort-Reset. Bei Registrierung Pflicht, bei Bestandsnutzern nachzutragen.
        public string? Email { get; set; }

        // true, wenn gerade ein Einmal-Passwort aktiv ist. Dann ist nur die Passwortänderung erlaubt.
        public bool MustChangePassword { get; set; } = false;

        // Ablaufzeitpunkt des Einmal-Passworts (UTC)
        public DateTime? PasswordResetExpires { get; set; }

        // Zustimmung zur Datenschutzerklärung: Zeitpunkt (UTC) und Fassung der Erklärung
        public DateTime? ConsentAcceptedAt { get; set; }
        public string? PrivacyVersion { get; set; }

        public ICollection<PersonEntity> Persons { get; set; } = new List<PersonEntity>();

        // Fehlgeschlagene Login-Versuche in Folge und Sperre bis (UTC)
        public int FailedLoginCount { get; set; } = 0;
        public DateTime? LockedUntil { get; set; }
    }
}
