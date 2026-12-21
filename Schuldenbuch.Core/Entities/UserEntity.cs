namespace Schuldenbuch.Core.Entities
{
    public class UserEntity
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        
        // Wird bei jeder Passwort-Änderung erhöht.Alte Tokens mit der alten Nummer werden abgelehnt.
        public int TokenVersion { get; set; } = 0;

        public ICollection<PersonEntity> Persons { get; set; } = new List<PersonEntity>();
    }
}