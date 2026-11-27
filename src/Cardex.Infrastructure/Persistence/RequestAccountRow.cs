namespace Cardex.Infrastructure.Persistence;

/// <summary>One assigned account of a request (table <c>RequestAccounts</c>); the domain keeps them as an ordered list, <see cref="Position"/> is the index.</summary>
internal sealed class RequestAccountRow
{
    public Guid RequestId { get; set; }
    public byte Position { get; set; }
    public string AccountNumber { get; set; } = "";
    public string Currency { get; set; } = "";
}
