using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// A single step in a playbook (e.g., "Call the office", "Send a follow-up email").
/// Steps form an ordered graph with dependency rules.
/// </summary>
public class PlaybookStep : Entity
{
    public Guid PlaybookId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public string? Instructions { get; set; }

    /// <summary>
    /// Order within the playbook. Steps with the same order run in parallel.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Optional — step that must be completed before this one activates.
    /// Null means the step is available immediately.
    /// </summary>
    public Guid? DependsOnStepId { get; set; }

    /// <summary>
    /// Estimated duration in minutes for this step.
    /// </summary>
    public int? EstimatedMinutes { get; set; }

    /// <summary>
    /// Points awarded on completion.
    /// </summary>
    public int PointsValue { get; set; }

    // Navigation
    public Playbook Playbook { get; set; } = null!;
    public PlaybookStep? DependsOnStep { get; set; }
    public ICollection<TaskInstance> TaskInstances { get; set; } = [];
}

