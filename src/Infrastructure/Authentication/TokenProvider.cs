using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Infrastructure.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SharedKernel;

namespace Infrastructure.Authentication;

internal sealed class TokenProvider(
    IOptions<JwtOptions> options,
    IDateTimeProvider dateTimeProvider)
{
    private readonly JwtOptions _options = options.Value;

    /// <summary>
    /// Creates a signed access token. Roles are included for clients; permissions are not,
    /// because authorization reads them from the database on every request
    /// (see PermissionAuthorizationHandler), so role changes apply immediately.
    /// </summary>
    /// <param name="user">Must have <see cref="ApplicationUser.UserRoles"/> and each role loaded.</param>
    public string Create(ApplicationUser user)
    {
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret)),
            SecurityAlgorithms.HmacSha256);

        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new("email_verified", user.EmailConfirmed.ToString().ToLowerInvariant()),
            .. user.UserRoles.Select(ur => new Claim(ClaimTypes.Role, ur.Role.Name ?? string.Empty))
        ];

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = dateTimeProvider.UtcNow.AddMinutes(_options.ExpirationInMinutes),
            SigningCredentials = credentials,
            Issuer = _options.Issuer,
            Audience = _options.Audience
        };

        return new JsonWebTokenHandler().CreateToken(tokenDescriptor);
    }

    /// <summary>A new opaque refresh token: 256 random bits, Base64-encoded. Only its hash is stored.</summary>
    public static string GenerateRefreshToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    /// <summary>
    /// SHA-256 of the token as uppercase hex. A plain hash (no salt or work factor) is enough
    /// because the input is 256 bits of randomness, not a guessable password.
    /// </summary>
    public static string HashRefreshToken(string refreshToken)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}
