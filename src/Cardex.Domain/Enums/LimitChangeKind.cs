namespace Cardex.Domain.Enums;

public enum LimitChangeKind
{
    Permanent = 1,
    /// <summary>Valid only between <c>TemporaryFrom</c> and <c>TemporaryTo</c>; never overwrites the card's standing limits.</summary>
    Temporary = 2
}
