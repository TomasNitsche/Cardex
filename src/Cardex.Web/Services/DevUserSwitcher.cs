namespace Cardex.Web.Services;

public sealed record DevUserEntry(string Key, string DisplayName, string Role);

/// <summary>
/// Development only: lists the users of <c>DevUsers</c> and switches the acting user of the whole web process
/// (it is a local developer tool — the choice is shared by every browser tab talking to this process).
/// </summary>
public sealed class DevUserSwitcher(IConfiguration configuration, CurrentUserOptions current, IWebHostEnvironment environment, AuthOptions auth)
{
    public bool Enabled => auth.IsDev && environment.IsDevelopment() && Users.Count > 1;

    public IReadOnlyList<DevUserEntry> Users =>
        configuration.GetSection("DevUsers").GetChildren()
            .Select(s => new DevUserEntry(s.Key, s["DisplayName"] ?? s.Key, s["Role"] ?? ""))
            .ToList();

    public string ActiveKey => current.UserName;

    public void Switch(string key)
    {
        if (!auth.IsDev || !environment.IsDevelopment()) return;
        var section = configuration.GetSection($"DevUsers:{key}");
        if (!section.Exists()) return;

        current.UserId = Guid.TryParse(section["UserId"], out var id) ? id : Guid.Empty;
        current.UserName = section["UserName"] ?? key;
        current.DisplayName = section["DisplayName"] ?? key;
        current.Role = section["Role"] ?? "";
        current.Initials = section["Initials"] ?? "";
    }
}
