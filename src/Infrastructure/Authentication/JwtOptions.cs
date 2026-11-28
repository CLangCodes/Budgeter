using System.Text;
using Microsoft.Extensions.Options;

namespace Infrastructure.Authentication;

/// <summary>
/// Token settings bound from the <c>Jwt</c> configuration section and validated at startup,
/// so a missing or weak secret stops the app from starting instead of failing on first login.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HS256 needs a key of at least 256 bits.</summary>
    public const int MinimumSecretBytes = 32;

    public string Secret { get; init; } = string.Empty;
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;

    /// <summary>Access token lifetime. Key name kept from the original configuration.</summary>
    public int ExpirationInMinutes { get; init; } = 60;

    /// <summary>Refresh token lifetime; each rotation issues a fresh token with this lifetime.</summary>
    public int RefreshTokenExpirationInDays { get; init; } = 1;
}

internal sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        List<string> failures = [];

        int secretBytes = Encoding.UTF8.GetByteCount(options.Secret ?? string.Empty);
        if (secretBytes < JwtOptions.MinimumSecretBytes)
        {
            failures.Add(
                $"Jwt:Secret must be at least {JwtOptions.MinimumSecretBytes} bytes (got {secretBytes}). " +
                "Set it with user secrets in development or the Jwt__Secret environment variable in deployment.");
        }
        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add("Jwt:Issuer must be set.");
        }
        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add("Jwt:Audience must be set.");
        }
        if (options.ExpirationInMinutes <= 0)
        {
            failures.Add("Jwt:ExpirationInMinutes must be positive.");
        }
        if (options.RefreshTokenExpirationInDays <= 0)
        {
            failures.Add("Jwt:RefreshTokenExpirationInDays must be positive.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
