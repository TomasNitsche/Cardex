namespace Cardex.Application.DTOs;

public sealed class AllowedDomainDto
{
    public Guid Id { get; set; }
    public string Domain { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public bool IsActive { get; set; }
}

/// <summary>Create (domain and company) or update (company and status — the domain itself never changes).</summary>
public sealed class AllowedDomainInput
{
    public string Domain { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
