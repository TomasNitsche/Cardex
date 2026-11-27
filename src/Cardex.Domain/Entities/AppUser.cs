using Cardex.Domain.Enums;

namespace Cardex.Domain.Entities;

public sealed class AppUser
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Requester;
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Administrator-assigned e-commerce approver function (not a base role). Used as the e-commerce approver of requests
    /// when the company directory does not name one.
    /// </summary>
    public bool IsECommerceApprover { get; set; }

    /// <summary>
    /// Administrator-assigned assistant function (not a base role): the person files and manages requests for other card holders,
    /// not only for themselves.
    /// </summary>
    public bool IsAssistant { get; set; }

    /// <summary>
    /// The person's immutable Microsoft (Entra ID) object id, stored at the first sign-in with Microsoft. From then on the person is
    /// recognised by it, not by the e-mail address in the token (which an administrator of the tenant can change).
    /// </summary>
    public string? MicrosoftObjectId { get; set; }
}
