using Cardex.Domain.Enums;

namespace Cardex.Application;

public static class RolePermissions
{
    public static bool CanSeeAllRequests(UserRole role) => role is UserRole.Processor or UserRole.Administrator;
    public static bool CanProcess(UserRole role) => role is UserRole.Processor or UserRole.Administrator;
    public static bool CanManageUsers(UserRole role) => role == UserRole.Administrator;
    public static bool CanManageAllowedDomains(UserRole role) => role == UserRole.Administrator;

    public static string Label(UserRole role) => role switch
    {
        UserRole.Requester => "Requester",
        UserRole.Processor => "Processor",
        UserRole.Administrator => "Administrator",
        _ => role.ToString()
    };
}
