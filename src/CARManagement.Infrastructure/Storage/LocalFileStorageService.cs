using CARManagement.Application.Modules.CARs;

namespace CARManagement.Infrastructure.Storage;

public sealed class LocalFileStorageService : IFileStorageService
{
    public async Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken = default)
    {
        var storageDirectory = Path.Combine(AppContext.BaseDirectory, "App_Data", "Attachments");
        Directory.CreateDirectory(storageDirectory);
        var storedFileName = $"{Guid.NewGuid():N}{Path.GetExtension(fileName)}";
        await using var output = File.Create(Path.Combine(storageDirectory, storedFileName));
        await content.CopyToAsync(output, cancellationToken);
        return storedFileName;
    }
}
