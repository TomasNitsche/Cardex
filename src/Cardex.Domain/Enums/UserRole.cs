namespace Cardex.Domain.Enums;

/// <summary>Base application role. Approver rights are not a role — they derive from being named on a request.</summary>
public enum UserRole
{
    Requester = 1,
    Processor = 2,
    Administrator = 3
}
