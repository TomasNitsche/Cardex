using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Cardex.Infrastructure.Persistence;

/// <summary>Used only by <c>dotnet ef</c> at design time (migrations). Override with env var CARDEX_CONNECTION.</summary>
public sealed class CardexDbContextFactory : IDesignTimeDbContextFactory<CardexDbContext>
{
    public CardexDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("CARDEX_CONNECTION")
                         ?? "Server=localhost\\SQLEXPRESS;Database=Cardex;Trusted_Connection=True;TrustServerCertificate=True";
        var options = new DbContextOptionsBuilder<CardexDbContext>().UseSqlServer(connection).Options;
        return new CardexDbContext(options);
    }
}
