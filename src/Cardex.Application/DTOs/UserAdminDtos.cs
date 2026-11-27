using Cardex.Domain.Enums;

namespace Cardex.Application.DTOs;

public sealed class UserAdminDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public bool IsECommerceApprover { get; set; }
    /// <summary>Files and manages requests for other card holders.</summary>
    public bool IsAssistant { get; set; }
    /// <summary>The account is bound to a Microsoft account (set at the first sign-in with Microsoft).</summary>
    public bool HasMicrosoftIdentity { get; set; }
}

/// <summary>Create (all fields) or update (user name is ignored — it is the login key and never changes).</summary>
public sealed class UserAdminInput
{
    public string UserName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Requester;
    public bool IsActive { get; set; } = true;
    public bool IsECommerceApprover { get; set; }
    /// <summary>Files and manages requests for other card holders.</summary>
    public bool IsAssistant { get; set; }
}
