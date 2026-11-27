using Cardex.Domain.Enums;

namespace Cardex.Application.Interfaces.Security;

/// <param name="IsAssistant">The administrator-assigned assistant function: files and manages requests for other card holders.</param>
public sealed record CurrentUserContext(Guid UserId, string UserName, string DisplayName, string Email, UserRole Role, bool IsAssistant = false);

public interface ICurrentUserAccessor
{
    CurrentUserContext? Current { get; }
    CurrentUserContext GetRequired();
}
