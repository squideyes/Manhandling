using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// Maps an external identity source (Discord guild, Google tenant) to a chapter.
/// Configured by Org Admins.
/// </summary>
public class IdentityProviderMapping : Entity
{
    public Guid OrganizationId { get; set; }
    public required string ProviderType { get; set; }
    public required string ExternalIdentifier { get; set; }
    public Guid? ChapterId { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// JSON array — maps external roles to Manhandling roles.
    /// </summary>
    public string? RoleMappings { get; set; }

    // Navigation
    public Organization Organization { get; set; } = null!;
    public Chapter? Chapter { get; set; }
}

