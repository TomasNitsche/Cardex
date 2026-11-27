namespace Cardex.Domain.Entities;

public sealed record CardType(
    string Code,
    string Name,
    decimal MaxTotalLimit,
    decimal DefaultCash,
    decimal DefaultNonCash,
    decimal DefaultTotal);
