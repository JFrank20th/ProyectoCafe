using Microsoft.AspNetCore.OutputCaching;
using ProyectoCafe.Application.Web.Abstractions;

namespace ProyectoCafe.API.Web;

public static class OutputCachePolicyNames
{
    public const string PublicContent = "PublicContent";
}

public sealed class OutputCacheInvalidator(IOutputCacheStore store) : IContentCacheInvalidator
{
    private readonly IOutputCacheStore _store = store;

    public async Task InvalidateAsync(IEnumerable<string> tags, CancellationToken ct)
    {
        foreach (var tag in tags.Where(t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.Ordinal))
        {
            await _store.EvictByTagAsync(tag, ct);
        }
    }
}
