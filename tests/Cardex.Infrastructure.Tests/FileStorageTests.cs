using System.Text;
using Cardex.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;

namespace Cardex.Infrastructure.Tests;

public sealed class FileStorageTests
{
    private static FileStorageRepository Storage(string? rootPath) =>
        new(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:RootPath"] = rootPath }).Build());

    [Theory]
    [InlineData("")]      // what the shipped appsettings.json contains
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Save_with_no_configured_folder_falls_back_to_the_temp_directory(string? rootPath)
    {
        var storage = Storage(rootPath);

        var key = await storage.SaveAsync(Guid.NewGuid(), "id-front.pdf", new MemoryStream(Encoding.UTF8.GetBytes("scan")));
        await using (var stream = await storage.OpenReadAsync(key))
        {
            Assert.NotNull(stream);
            Assert.Equal("scan", await new StreamReader(stream!).ReadToEndAsync());
        }
        await storage.DeleteAsync(key);
    }

    [Fact]
    public async Task Open_refuses_keys_that_escape_the_storage_folder()
    {
        var storage = Storage(Path.Combine(Path.GetTempPath(), "cardex-tests-" + Guid.NewGuid().ToString("N")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => storage.OpenReadAsync(Path.Combine("..", "..", "windows", "win.ini")));
    }
}
