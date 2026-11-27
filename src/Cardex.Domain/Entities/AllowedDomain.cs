namespace Cardex.Domain.Entities;

/// <summary>
/// An e-mail domain whose owners may sign in with an e-mail code (one per company that may request cards).
/// Managed by administrators; the domain is stored in lower case without a leading "@".
/// </summary>
public sealed class AllowedDomain
{
    public Guid Id { get; set; }
    public string Domain { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
