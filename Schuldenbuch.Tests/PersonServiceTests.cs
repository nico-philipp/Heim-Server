using NSubstitute;
using Schuldenbuch.Core.Entities;
using Schuldenbuch.Core.Interfaces;
using Schuldenbuch.Core.Services;
using Schuldenbuch.Core.DTOs.PersonDtos;

namespace Schuldenbuch.Tests;

public class PersonServiceTests
{
    [Fact]
    public async Task DeletePerson_FremdeUserId_LiefertNotFound()
    {
        // Arrange: Die Datenbank findet Person 5 nicht für User 2
        var db = Substitute.For<ISchuldenbuchDatabase>();
        db.GetOwnedPersonAsync(5, 2).Returns((PersonEntity?)null);
        var service = new PersonService(db);

        // Act
        var result = await service.DeletePersonAsync(5, 2);

        // Assert: Ergebnis ist NotFound, und es wurde nichts gelöscht
        Assert.Equal(DeleteStatus.NotFound, result.Status);
        await db.DidNotReceive().DeletePersonAsync(Arg.Any<int>());
    }

    [Fact]
    public async Task DeletePerson_EigeneUserId_LoeschtPerson()
    {
        // Arrange: Person 5 gehört User 1
        var person = new PersonEntity { Id = 5, UserId = 1, Name = "Test" };
        var db = Substitute.For<ISchuldenbuchDatabase>();
        db.GetOwnedPersonAsync(5, 1).Returns(person);
        var service = new PersonService(db);

        // Act
        var result = await service.DeletePersonAsync(5, 1);

        // Assert: Erfolg, und die Löschung wurde aufgerufen
        Assert.Equal(DeleteStatus.Success, result.Status);
        await db.Received(1).DeletePersonAsync(5);
    }
}