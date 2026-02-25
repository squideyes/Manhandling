using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// A volunteer enrolled in a campaign.
/// </summary>
public class CampaignParticipant : Entity
{
    public Guid CampaignId { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset EnrolledAt { get; set; }

    // Navigation
    public Campaign Campaign { get; set; } = null!;
    public User User { get; set; } = null!;
}

