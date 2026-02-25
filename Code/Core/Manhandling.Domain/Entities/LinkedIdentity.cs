using Manhandling.Domain.Common;
using Manhandling.Domain.Enums;

namespace Manhandling.Domain.Entities;

/// <summary>
/// An external identity provider credential linked to a user.
/// A user may have multiple (Discord + Google + Email, etc.).
/// </summary>
public class LinkedIdentity : Entity
{
    public Guid UserId { get; set; }
    public ProviderType ProviderType { get; set; }
    public required string ExternalUserId { get; set; }
    public string? ExternalUsername { get; set; }
    public string? VerifiedEmail { get; set; }
    public bool IsPrimary { get; set; }
    public DateTimeOffset LinkedAt { get; set; }

    /// <summary>
    /// JSON blob — guild memberships, roles, avatar URL, etc.
    /// </summary>
    public string? ProviderMetadata { get; set; }

    // Navigation
    public User User { get; set; } = null!;
}

