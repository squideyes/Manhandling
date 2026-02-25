using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// Regional or thematic division within an organization (e.g., PauseAI US, PauseAI UK).
/// Most work is chapter-scoped; cross-chapter campaigns are the exception.
/// </summary>
public class Chapter : Entity, IAuditable
{
    public Guid OrganizationId { get; set; }
    public required string Name { get; set; }
    public required string Slug { get; set; }
    public string? Description { get; set; }
    public string? TimeZone { get; set; }

    // Navigation
    public Organization Organization { get; set; } = null!;
    public ICollection<User> Members { get; set; } = [];
    public ICollection<Campaign> Campaigns { get; set; } = [];
    public ICollection<Target> Targets { get; set; } = [];
    public ICollection<Session> Sessions { get; set; } = [];
}

