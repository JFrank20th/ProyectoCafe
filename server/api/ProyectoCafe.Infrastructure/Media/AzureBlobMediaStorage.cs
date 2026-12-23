using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;
using ProyectoCafe.Application.Web.Abstractions;

namespace ProyectoCafe.Infrastructure.Media;

public sealed class AzureBlobMediaStorage : IMediaStorage
{
    private readonly BlobContainerClient _container;

    public AzureBlobMediaStorage(IOptions<MediaStorageOptions> options)
    {
        var value = options.Value;
        var serviceUri = value.BlobServiceUri?.Trim();
        if (string.IsNullOrWhiteSpace(serviceUri))
        {
            if (string.IsNullOrWhiteSpace(value.AccountName))
            {
                throw new InvalidOperationException("Storage:BlobServiceUri o Storage:AccountName es requerido.");
            }

            serviceUri = $"https://{value.AccountName}.blob.core.windows.net";
        }

        var service = new BlobServiceClient(new Uri(serviceUri), new DefaultAzureCredential());
        _container = service.GetBlobContainerClient(value.ContainerName);
    }

    public async Task UploadAsync(
        string blobName,
        ReadOnlyMemory<byte> content,
        string contentType,
        string cacheControl,
        CancellationToken ct)
    {
        var blob = _container.GetBlobClient(blobName);
        await using var stream = new MemoryStream(content.ToArray(), writable: false);
        var headers = new BlobHttpHeaders
        {
            ContentType = contentType,
            CacheControl = cacheControl,
        };
        await blob.UploadAsync(
            stream,
            new BlobUploadOptions { HttpHeaders = headers },
            ct);
    }

    public async Task DeleteAsync(string blobName, CancellationToken ct)
    {
        var blob = _container.GetBlobClient(blobName);
        await blob.DeleteIfExistsAsync(cancellationToken: ct);
    }

    public async Task<int> DeleteByPrefixAsync(string prefix, CancellationToken ct)
    {
        var deleted = 0;
        await foreach (var item in _container.GetBlobsAsync(
            BlobTraits.None,
            BlobStates.None,
            prefix,
            ct))
        {
            var blob = _container.GetBlobClient(item.Name);
            if (await blob.DeleteIfExistsAsync(cancellationToken: ct))
            {
                deleted++;
            }
        }

        return deleted;
    }
}

/// <summary>
/// Implementación usada solo cuando Storage no está configurado (por ejemplo,
/// pruebas locales sin Azurite). Las lecturas/borrados son no-op; la subida
/// falla de forma explícita para no simular un almacenamiento inexistente.
/// </summary>
public sealed class UnconfiguredMediaStorage : IMediaStorage
{
    public Task UploadAsync(
        string blobName,
        ReadOnlyMemory<byte> content,
        string contentType,
        string cacheControl,
        CancellationToken ct) =>
        throw new InvalidOperationException("El almacenamiento de medios no está configurado.");

    public Task DeleteAsync(string blobName, CancellationToken ct) => Task.CompletedTask;

    public Task<int> DeleteByPrefixAsync(string prefix, CancellationToken ct) => Task.FromResult(0);
}
