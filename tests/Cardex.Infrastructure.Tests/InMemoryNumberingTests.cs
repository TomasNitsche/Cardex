using Cardex.Infrastructure.Persistence;

namespace Cardex.Infrastructure.Tests;

/// <summary>The in-memory store has no identity column; requests must still be numbered 1, 2, 3 ... like on SQL Server.</summary>
public sealed class InMemoryNumberingTests
{
    [Fact]
    public async Task Saved_requests_get_consecutive_numbers_and_keep_them_on_update()
    {
        var db = TestDb.Create();
        await db.Users.AddIfNotExistsAsync(DevSeedData.Users()[0]);

        var first = DevSeedData.Requests()[0];
        var second = DevSeedData.Requests()[1];
        await db.Requests.SaveAsync(first);
        await db.Requests.SaveAsync(second);

        Assert.Equal(1, first.Number);
        Assert.Equal(2, second.Number);

        first.ProcessorNote = "changed";
        first.Number = 99; // never written after creation
        await db.Requests.SaveAsync(first);
        var loaded = (await db.Requests.GetByIdAsync(first.Id))!;
        Assert.Equal(1, loaded.Number);
        Assert.Equal("changed", loaded.ProcessorNote);
    }

    [Fact]
    public async Task A_status_can_be_claimed_only_once()
    {
        var db = TestDb.Create();
        var request = DevSeedData.Requests()[0];
        request.Status = Cardex.Domain.Enums.RequestStatus.Approved;
        await db.Requests.SaveAsync(request);

        var claims = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => db.Requests.TryChangeStatusAsync(
            request.Id, Cardex.Domain.Enums.RequestStatus.Approved, Cardex.Domain.Enums.RequestStatus.SentToBank, DateTime.UtcNow)));

        Assert.Single(claims, c => c);
        Assert.Equal(Cardex.Domain.Enums.RequestStatus.SentToBank, (await db.Requests.GetByIdAsync(request.Id))!.Status);
    }
}
