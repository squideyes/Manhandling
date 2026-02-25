using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// Join entity linking a campaign to one of its targets.
/// </summary>
public class CampaignTarget : Entity
{
    public Guid CampaignId { get; set; }
    public Guid TargetId { get; set; }

    // Navigation
    public Campaign Campaign { get; set; } = null!;
    public Target Target { get; set; } = null!;
}

