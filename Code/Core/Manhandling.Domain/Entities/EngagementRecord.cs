using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// A touchpoint with a target — appended to the target's engagement history
/// every time a task is completed against them.
/// </summary>
public class EngagementRecord : Entity
{
    public Guid TargetId { get; set; }
    public Guid CampaignId { get; set; }
    public Guid? TaskInstanceId { get; set; }
    public Guid? UserId { get; set; }

    public required string ContactMethod { get; set; }
    public string? Summary { get; set; }
    public string? Outcome { get; set; }
    public DateTimeOffset ContactedAt { get; set; }

    // Navigation
    public Target Target { get; set; } = null!;
    public Campaign Campaign { get; set; } = null!;
    public TaskInstance? TaskInstance { get; set; }
    public User? User { get; set; }
}

