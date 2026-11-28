using Infrastructure.Identity;

namespace Infrastructure.Authentication;

/// <summary>
/// One link in a refresh-token chain. Each login starts a new family (one per device or
/// session); every refresh revokes the presented token and issues its replacement in the
/// same family. Presenting an already-revoked token means it was stolen or replayed, so the
/// whole family is revoked.
/// </summary>
public sealed class RefreshToken
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }

    /// <summary>SHA-256 hex of the token handed to the client; the token itself is never stored.</summary>
    public string TokenHash { get; init; } = string.Empty;

    /// <summary>Shared by every token descended from the same login.</summary>
    public Guid FamilyId { get; init; }

    public DateTime CreatedOnUtc { get; init; }
    public DateTime ExpiresOnUtc { get; init; }
    public DateTime? RevokedOnUtc { get; set; }

    /// <summary>The token that replaced this one when it was rotated; null if revoked by logout or reuse.</summary>
    public Guid? ReplacedById { get; set; }

    public ApplicationUser User { get; init; } = null!;
}
