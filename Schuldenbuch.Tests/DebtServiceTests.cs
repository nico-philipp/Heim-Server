using NSubstitute;
using Schuldenbuch.Core.Entities;
using Schuldenbuch.Core.Interfaces;
using Schuldenbuch.Core.Services;
using Schuldenbuch.Core.DTOs.DebtDtos;

namespace Schuldenbuch.Tests;

public class DebtServiceTests
{
    [Fact]
    public async Task DeleteDebt_FremderUser_LiefertNotFound()
    {
        // Arrange: Schuld 7 gehört nicht User 2
        var db = Substitute.For<ISchuldenbuchDatabase>();
        db.GetOwnedDebtAsync(7, 2).Returns((DebtEntity?)null);
        var service = new DebtService(db);

        // Act
        var result = await service.DeleteDebtAsync(7, 2);

        // Assert: NotFound, und nichts wurde gelöscht
        Assert.Equal(DeleteStatus.NotFound, result.Status);
        await db.DidNotReceive().DeleteDebtAsync(Arg.Any<int>());
    }

    [Fact]
    public async Task DeleteDebt_EigeneSchuld_LoeschtSchuld()
    {
        // Arrange: Schuld 7 gehört User 1
        var debt = new DebtEntity { Id = 7, Amount = 100m, PersonId = 5 };
        var db = Substitute.For<ISchuldenbuchDatabase>();
        db.GetOwnedDebtAsync(7, 1).Returns(debt);
        var service = new DebtService(db);

        // Act
        var result = await service.DeleteDebtAsync(7, 1);

        // Assert: Erfolg, und die Löschung wurde aufgerufen
        Assert.Equal(DeleteStatus.Success, result.Status);
        await db.Received(1).DeleteDebtAsync(7);
    }

    [Fact]
    public async Task UpdateDebt_FremderUser_ÄndertNichts()
    {
        // Arrange: Schuld 7 gehört nicht User 2
        var db = Substitute.For<ISchuldenbuchDatabase>();
        db.GetOwnedDebtAsync(7, 2).Returns((DebtEntity?)null);
        var service = new DebtService(db);

        // Act
        var result = await service.UpdateDebtAsync(7, "10", 2);

        // Assert: Fehler, und weder Update noch Löschung
        Assert.Equal(UpdateStatus.Failed, result.Status);
        await db.DidNotReceive().UpdateDebtAsync(Arg.Any<DebtEntity>());
        await db.DidNotReceive().DeleteDebtAsync(Arg.Any<int>());
    }
}