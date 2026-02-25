using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// Append-only audit log entry. Captures all mutations for compliance.
/// </summary>
public class AuditLogEntry : Entity
{
    public Guid OrganizationId { get; set; }
    public Guid? ChapterId { get; set; }
    public Guid? UserId { get; set; }

    public required string EntityType { get; set; }
    public Guid EntityId { get; set; }
    public required string Action { get; set; }

    /// <summary>
    /// JSON diff of old → new values (or full snapshot for creates).
    /// </summary>
    public string? Payload { get; set; }

    public DateTimeOffset Timestamp { get; set; }

    // Navigation
    public Organization Organization { get; set; } = null!;
}

