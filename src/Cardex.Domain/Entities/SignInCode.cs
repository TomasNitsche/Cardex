namespace Cardex.Domain.Entities;

/// <summary>
/// One sign-in attempt by e-mail code. Only a hash of the code is kept. A row without a hash records a request that
/// was refused (address not allowed) so that throttling treats every address alike and nothing reveals which are allowed.
/// </summary>
public sealed class SignInCode
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string? CodeHash { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public DateTime? ConsumedAt { get; set; }
    public string? RequestIp { get; set; }
}
