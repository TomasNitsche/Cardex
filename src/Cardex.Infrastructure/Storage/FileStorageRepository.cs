using Cardex.Application.Interfaces.Services;
using Microsoft.Extensions.Configuration;

namespace Cardex.Infrastructure.Storage;

/// <summary>Stores attachments in a restricted folder (<c>Storage:RootPath</c>). Keys are relative paths; never user input.</summary>
public sealed class FileStorageRepository(IConfiguration configuration) : IFileStorage
{
    // An empty value (the shipped appsettings.json has "") means: use the default folder in the system temp directory.
    private string Root => Path.GetFullPath(
        string.IsNullOrWhiteSpace(configuration["Storage:RootPath"])
            ? Path.Combine(Path.GetTempPath(), "cardex-storage")
            : configuration["Storage:RootPath"]!);

    public async Task<string> SaveAsync(Guid requestId, string fileName, Stream content, CancellationToken ct = default)
    {
        var safeName = Path.GetFileName(fileName);
        var key = Path.Combine(requestId.ToString("N"), $"{Guid.NewGuid():N}_{safeName}");
        var full = Resolve(key);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await using var fs = File.Create(full);
        await content.CopyToAsync(fs, ct);
        return key;
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct = default)
    {
        var full = Resolve(storageKey);
        Stream? s = File.Exists(full) ? new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read) : null;
        return Task.FromResult(s);
    }

    public Task DeleteAsync(string storageKey, CancellationToken ct = default)
    {
        var full = Resolve(storageKey);
        if (File.Exists(full)) File.Delete(full);
        return Task.CompletedTask;
    }

    private string Resolve(string key)
    {
        var full = Path.GetFullPath(Path.Combine(Root, key));
        if (!full.StartsWith(Root, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Invalid storage key.");
        return full;
    }
}
