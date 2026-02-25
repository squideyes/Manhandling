using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// A facilitated meeting (e.g., a letter-writing session, a phone-bank session).
/// Chapter-scoped.
/// </summary>
public class Session : Entity, IAuditable
{
    public Guid OrganizationId { get; set; }
    public Guid ChapterId { get; set; }
    public Guid? CampaignId { get; set; }
    public Guid? HostUserId { get; set; }

    public required string Title { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset ScheduledStart { get; set; }
    public DateTimeOffset? ScheduledEnd { get; set; }

    // Meeting provider
    public string? MeetingUrl { get; set; }
    public string? MeetingProvider { get; set; }
    public string? MeetingProviderMetadata { get; set; }

    public string? Notes { get; set; }

    // Navigation
    public Organization Organization { get; set; } = null!;
    public Chapter Chapter { get; set; } = null!;
    public Campaign? Campaign { get; set; }
    public User? Host { get; set; }
    public ICollection<SessionParticipant> Participants { get; set; } = [];
}

