using Cardex.Application.Interfaces.Repositories;
using Cardex.Application.Interfaces.Services;
using Cardex.Domain.Entities;

namespace Cardex.Infrastructure.Persistence;

public sealed class DevSeedService(IUserRepository users, ICardRequestRepository requests, IAllowedDomainRepository domains) : IDevSeedService
{
    public async Task<string> SeedAsync(CancellationToken ct = default)
    {
        // The dev users and the demo requests use @cardex.test addresses, so that domain may sign in.
        if (await domains.GetByDomainAsync(DevSeedData.TestDomain, ct) is null)
            await domains.AddAsync(new AllowedDomain { Id = Guid.NewGuid(), Domain = DevSeedData.TestDomain, CompanyName = "HC Sparta Praha (test data)", IsActive = true }, ct);

        foreach (var user in DevSeedData.Users())
            await users.AddIfNotExistsAsync(user, ct);

        // Demo requests only into an empty register, so a restart never duplicates them.
        var seededRequests = 0;
        if ((await requests.ListAllAsync(ct)).Count == 0)
        {
            foreach (var request in DevSeedData.Requests())
            {
                await requests.SaveAsync(request, ct);
                seededRequests++;
            }
        }

        return $"Dev seed: {DevSeedData.Users().Count} users ensured, {seededRequests} demo request(s) added.";
    }
}
