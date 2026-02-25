using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// A person or entity that volunteers engage with (e.g., a congressperson, a local official).
/// Chapter-scoped by default; can be shared into cross-chapter campaigns by reference.
/// </summary>
public class Target : Entity, IAuditable
{
    public Guid OrganizationId { get; set; }
    public Guid ChapterId { get; set; }

    public required string Name { get; set; }
    public string? Title { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? District { get; set; }
    public string? Notes { get; set; }

    // Navigation
    public Organization Organization { get; set; } = null!;
    public Chapter Chapter { get; set; } = null!;
    public ICollection<EngagementRecord> EngagementHistory { get; set; } = [];
    public ICollection<TaskInstance> TaskInstances { get; set; } = [];
}

