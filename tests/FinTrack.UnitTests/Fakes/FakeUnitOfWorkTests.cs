using FinTrack.Domain.Entities;

namespace FinTrack.UnitTests.Fakes;

public class FakeUnitOfWorkTests
{
    [Fact]
    public async Task SaveChangesAsync_Success_CommitsChanges()
    {
        var factory = new FakeUnitOfWorkFactory();

        using (var unitOfWork = factory.Create())
        {
            await unitOfWork.Accounts.AddAsync(new Account { Name = "Карта" });
            await unitOfWork.SaveChangesAsync();
        }

        Assert.Single(factory.Data.Accounts);
    }

    [Fact]
    public async Task SaveChangesAsync_Failure_DoesNotCommitChanges()
    {
        var factory = new FakeUnitOfWorkFactory { FailOnSave = true };

        using (var unitOfWork = factory.Create())
        {
            await unitOfWork.Accounts.AddAsync(new Account { Name = "Карта" });

            await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.SaveChangesAsync());
        }

        Assert.Empty(factory.Data.Accounts);
    }

    [Fact]
    public async Task AddAsync_WithoutId_AssignsIncrementingIds()
    {
        var factory = new FakeUnitOfWorkFactory();
        using var unitOfWork = factory.Create();

        var first = new Account { Name = "Первый" };
        var second = new Account { Name = "Второй" };
        await unitOfWork.Accounts.AddAsync(first);
        await unitOfWork.Accounts.AddAsync(second);

        Assert.Equal(1, first.Id);
        Assert.Equal(2, second.Id);
    }
}