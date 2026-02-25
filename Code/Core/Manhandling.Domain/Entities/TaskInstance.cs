using Manhandling.Domain.Common;
using Manhandling.Domain.Enums;

namespace Manhandling.Domain.Entities;

/// <summary>
/// One instance of a playbook step applied to a specific target.
/// Created as Step × Target when a campaign activates targets.
/// </summary>
public class TaskInstance : Entity, IAuditable
{
    public Guid CampaignId { get; set; }
    public Guid PlaybookStepId { get; set; }
    public Guid TargetId { get; set; }
    public Guid? AssignedToUserId { get; set; }

    public TaskInstanceStatus Status { get; set; } = TaskInstanceStatus.Pending;

    public DateTimeOffset? AssignedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    // Completion record (inline — method, artifacts, notes)
    public string? CompletionMethod { get; set; }
    public string? CompletionNotes { get; set; }
    /// <summary>
    /// JSON array of artifact URLs (call recording, screenshot, etc.)
    /// </summary>
    public string? CompletionArtifacts { get; set; }

    // Navigation
    public Campaign Campaign { get; set; } = null!;
    public PlaybookStep PlaybookStep { get; set; } = null!;
    public Target Target { get; set; } = null!;
    public User? AssignedTo { get; set; }
}

