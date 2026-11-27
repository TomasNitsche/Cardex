using Cardex.Application.Interfaces.Repositories;
using Cardex.Infrastructure.Integrations;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Cardex.Api.Tests;

/// <summary>
/// The real API in memory: in-memory store, dev seed (the @cardex.test people and domain) and the settings a test asks for.
/// Settings go through <c>UseSetting</c> because the API reads some of them while it is being built.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    // The dev seed users (Cardex.Infrastructure DevSeedData).
    public static readonly Guid Josef = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");
    public static readonly Guid Admin = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000006");

    private readonly string _environment;
    private readonly Dictionary<string, string?> _settings;

    public ApiFactory(string? sharedKey = "test-key", string environment = "Development", Dictionary<string, string?>? extra = null)
    {
        _environment = environment;
        _settings = new Dictionary<string, string?>
        {
            ["Persistence:Provider"] = "InMemory",
            ["Database:AutoMigrate"] = "false",
            ["DevSeedOnStartup"] = "true",
            ["Mail:Provider"] = "InMemory",
            ["Api:SharedKey"] = sharedKey,
            ["SignIn:CodePepper"] = "test-pepper"
        };
        foreach (var (key, value) in extra ?? []) _settings[key] = value;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        foreach (var (key, value) in _settings) builder.UseSetting(key, value);
    }

    /// <summary>A client that sends the shared key (and, when given, the user id) like the web app does.</summary>
    public HttpClient CreateWebClient(Guid? userId = null, string? key = "test-key")
    {
        var client = CreateClient();
        if (key is not null) client.DefaultRequestHeaders.Add("X-Cardex-Api-Key", key);
        if (userId is not null) client.DefaultRequestHeaders.Add("X-Cardex-User-Id", userId.Value.ToString());
        return client;
    }

    /// <summary>The fake mail sender, to read what the API "sent".</summary>
    public InMemoryMailSender Mail => (InMemoryMailSender)Services.GetRequiredService<Cardex.Application.Interfaces.Integrations.IMailSender>();

    public async Task DeactivateAsync(Guid userId)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var user = (await users.GetByIdAsync(userId))!;
        user.IsActive = false;
        await users.UpdateAsync(user);
    }
}
