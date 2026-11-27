namespace Cardex.Application.Interfaces.Services;

/// <summary>Development seeding (users + demo requests), identical for every persistence provider. Idempotent.</summary>
public interface IDevSeedService
{
    Task<string> SeedAsync(CancellationToken ct = default);
}
