using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// An ordered set of steps that define the workflow for a campaign.
/// One playbook per campaign.
/// </summary>
public class Playbook : Entity
{
    public Guid CampaignId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }

    // Navigation
    public Campaign Campaign { get; set; } = null!;
    public ICollection<PlaybookStep> Steps { get; set; } = [];
}

