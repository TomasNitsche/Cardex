using Cardex.Application.Interfaces.Integrations;
using Cardex.Application.Interfaces.Repositories;
using Cardex.Application.Interfaces.Services;
using Cardex.Infrastructure.Integrations;
using Cardex.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Cardex.Infrastructure.Tests;

/// <summary>How the infrastructure is wired from settings: providers, the mail sender, database preparation and the dev seed.</summary>
public sealed class InfrastructureSetupTests
{
    private static (ServiceProvider Provider, IConfiguration Config) Build(Dictionary<string, string?>? settings = null)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings ?? []).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(config);
        return (services.BuildServiceProvider(), config);
    }

    [Fact]
    public void An_unknown_persistence_provider_is_refused_with_a_clear_message()
    {
        var (provider, _) = Build(new() { ["Persistence:Provider"] = "Oracle" });

        var ex = Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<CardexDbContext>());
        Assert.Contains("Persistence:Provider", ex.Message);
    }

    [Fact]
    public void The_sql_provider_needs_a_connection_string()
    {
        var (provider, _) = Build(new() { ["Persistence:Provider"] = "Sql" });

        var ex = Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<CardexDbContext>());
        Assert.Contains("ConnectionStrings:Cardex", ex.Message);
    }

    [Fact]
    public void By_default_the_mail_is_the_fake_one_that_sends_nothing()
    {
        var (provider, _) = Build();

        Assert.IsType<InMemoryMailSender>(provider.GetRequiredService<IMailSender>());
    }

    [Fact]
    public void An_unknown_mail_provider_is_refused()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => Build(new() { ["Mail:Provider"] = "Pigeon" }));
        Assert.Contains("Mail:Provider", ex.Message);
    }

    [Fact]
    public async Task Preparing_the_in_memory_store_works_and_can_be_repeated()
    {
        var (provider, config) = Build();

        await provider.InitializeDatabaseAsync(config);
        await provider.InitializeDatabaseAsync(config);
    }

    [Fact]
    public async Task The_dev_seed_creates_the_users_the_demo_requests_and_the_test_domain_once()
    {
        var (provider, config) = Build();
        await provider.InitializeDatabaseAsync(config);

        for (var run = 0; run < 2; run++)
        {
            using var scope = provider.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IDevSeedService>().SeedAsync();
        }

        using var check = provider.CreateScope();
        var domains = await check.ServiceProvider.GetRequiredService<IAllowedDomainRepository>().ListAsync();
        var users = await check.ServiceProvider.GetRequiredService<IUserRepository>().ListAsync();
        var requests = await check.ServiceProvider.GetRequiredService<ICardRequestRepository>().ListAllAsync();
        Assert.Equal(DevSeedData.TestDomain, Assert.Single(domains).Domain);
        Assert.Equal(DevSeedData.Users().Count, users.Count);
        Assert.Equal(DevSeedData.Requests().Count, requests.Count);
    }
}
