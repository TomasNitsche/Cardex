using Cardex.Domain.Entities;

namespace Cardex.Application;

/// <summary>Card type codebook. Lives in code; a change is a change of this list (and of the seed).</summary>
public static class CardTypeCatalog
{
    public static readonly IReadOnlyList<CardType> All =
    [
        new("MC_EMBOSSED", "MC embossed", 200_000m, 20_000m, 180_000m, 200_000m),
        new("MC_GOLD", "MC Gold", 500_000m, 50_000m, 450_000m, 500_000m)
    ];

    public static CardType? Find(string? code) =>
        All.FirstOrDefault(t => string.Equals(t.Code, code, StringComparison.OrdinalIgnoreCase));
}
