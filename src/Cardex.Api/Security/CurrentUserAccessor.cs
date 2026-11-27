using Cardex.Application.Interfaces.Security;
using Cardex.Domain.Enums;

namespace Cardex.Api.Security;

public sealed class CurrentUserAccessor : ICurrentUserAccessor
{
    private CurrentUserContext? _current;

    public CurrentUserContext? Current => _current;

    public CurrentUserContext GetRequired() =>
        _current ?? throw new UnauthorizedAccessException("User context is required.");

    internal void SetUser(Guid userId, string userName, string displayName, string email, UserRole role, bool isAssistant = false) =>
        _current = new CurrentUserContext(userId, userName, displayName, email, role, isAssistant);
}
