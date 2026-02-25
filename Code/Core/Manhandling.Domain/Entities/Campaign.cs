using Manhandling.Domain.Common;
using Manhandling.Domain.Enums;

namespace Manhandling.Domain.Entities;

/// <summary>
/// A coordinated effort around a set of targets using a playbook.
/// Usually chapter-scoped; cross-chapter campaigns reference multiple chapters.
/// </summary>
public class Campaign : Entity, IAuditable
{
    public Guid OrganizationId { get; set; }
    public Guid? ChapterId { get; set; }

    public required string Name { get; set; }
    public string? Description { get; set; }
    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;
    public bool IsCrossChapter { get; set; }

    public DateTimeOffset? StartsAt { get; set; }
    public DateTimeOffset? EndsAt { get; set; }

    // Navigation
    public Organization Organization { get; set; } = null!;
    public Chapter? Chapter { get; set; }
    public Playbook? Playbook { get; set; }
    public ICollection<CampaignTarget> CampaignTargets { get; set; } = [];
    public ICollection<CampaignParticipant> Participants { get; set; } = [];
}

