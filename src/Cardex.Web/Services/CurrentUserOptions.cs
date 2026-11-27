namespace Cardex.Web.Services;

/// <summary>Who the web app acts as (dev user switching via <c>ActiveDevUser</c>). Replaced by real authentication later.</summary>
public sealed class CurrentUserOptions
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = "";
    public string Initials { get; set; } = "";
}
