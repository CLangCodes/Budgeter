using System.Reflection;
using Application.Abstractions.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Infrastructure.Authorization;

/// <summary>
/// Turns a permission name used as a policy name (via <c>HasPermission</c>) into a policy
/// with a <see cref="PermissionRequirement"/>.
/// <para>
/// Stateless and registered as a singleton. It never writes to the shared
/// <see cref="AuthorizationOptions"/> (that dictionary is not safe for concurrent writes);
/// ASP.NET Core already caches the combined policy per endpoint.
/// </para>
/// <para>
/// Only names declared in <see cref="Permissions"/> are accepted. Any other name returns
/// null, so a mistyped permission fails loudly ("policy not found") instead of
/// silently making an endpoint unreachable.
/// </para>
/// </summary>
internal sealed class PermissionAuthorizationPolicyProvider(IOptions<AuthorizationOptions> options)
    : DefaultAuthorizationPolicyProvider(options)
{
    internal static readonly IReadOnlySet<string> KnownPermissions = typeof(Permissions)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f is { IsLiteral: true, IsInitOnly: false } && f.FieldType == typeof(string))
        .Select(f => (string)f.GetRawConstantValue()!)
        .ToHashSet(StringComparer.Ordinal);

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        AuthorizationPolicy? policy = await base.GetPolicyAsync(policyName);
        if (policy is not null)
        {
            return policy;
        }

        if (!KnownPermissions.Contains(policyName))
        {
            return null;
        }

        return new AuthorizationPolicyBuilder()
            .AddRequirements(new PermissionRequirement(policyName))
            .Build();
    }
}
