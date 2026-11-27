namespace Cardex.Application.Interfaces.Services;

public interface IFileStorage
{
    /// <summary>Stores the content and returns an opaque storage key.</summary>
    Task<string> SaveAsync(Guid requestId, string fileName, Stream content, CancellationToken ct = default);
    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken ct = default);
    Task DeleteAsync(string storageKey, CancellationToken ct = default);
}
