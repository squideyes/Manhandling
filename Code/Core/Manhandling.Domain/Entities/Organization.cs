using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// Top-level tenant boundary. All data is hard-isolated by OrganizationId.
/// </summary>
public class Organization : Entity, IAuditable
{
    public required string Name { get; set; }
    public required string Slug { get; set; }

    // Navigation
    public ICollection<Chapter> Chapters { get; set; } = [];
    public ICollection<User> Users { get; set; } = [];
    public ICollection<IdentityProviderMapping> IdentityProviderMappings { get; set; } = [];
    public ICollection<AuditLogEntry> AuditLogEntries { get; set; } = [];
}

