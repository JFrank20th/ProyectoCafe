using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace ProyectoCafe.API.Auth;

public sealed class PermissionPolicyProvider : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider _fallback;
    private readonly ConcurrentDictionary<string, AuthorizationPolicy> _cache = new(StringComparer.OrdinalIgnoreCase);

    public PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
    {
        _fallback = new DefaultAuthorizationPolicyProvider(options);
    }

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => _fallback.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _fallback.GetFallbackPolicyAsync();

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(Permissions.PolicyAnyPrefix, StringComparison.OrdinalIgnoreCase))
        {
            if (_cache.TryGetValue(policyName, out var cachedAny))
            {
                return Task.FromResult<AuthorizationPolicy?>(cachedAny);
            }

            var anyPayload = policyName[Permissions.PolicyAnyPrefix.Length..];
            var requirements = new List<PermissionRequirement>();
            foreach (var item in anyPayload.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                var itemParts = item.Split(':', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                if (itemParts.Length != 2)
                {
                    return Task.FromResult<AuthorizationPolicy?>(null);
                }

                requirements.Add(new PermissionRequirement(itemParts[0], itemParts[1]));
            }

            if (requirements.Count == 0)
            {
                return Task.FromResult<AuthorizationPolicy?>(null);
            }

            var anyPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionAnyRequirement(requirements))
                .Build();
            _cache.TryAdd(policyName, anyPolicy);
            return Task.FromResult<AuthorizationPolicy?>(anyPolicy);
        }

        if (!policyName.StartsWith(Permissions.PolicyPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return _fallback.GetPolicyAsync(policyName);
        }

        if (_cache.TryGetValue(policyName, out var cached))
        {
            return Task.FromResult<AuthorizationPolicy?>(cached);
        }

        var payload = policyName[Permissions.PolicyPrefix.Length..];
        var parts = payload.Split(':', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
        {
            return Task.FromResult<AuthorizationPolicy?>(null);
        }

        var modulo = parts[0];
        var accion = parts[1];

        var policy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(modulo, accion))
            .Build();

        _cache.TryAdd(policyName, policy);
        return Task.FromResult<AuthorizationPolicy?>(policy);
    }
}
