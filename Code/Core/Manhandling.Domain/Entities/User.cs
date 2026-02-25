using Manhandling.Domain.Common;
using Manhandling.Domain.Enums;

namespace Manhandling.Domain.Entities;

/// <summary>
/// A person in the system. Org-wide identity, chapter-affiliated.
/// </summary>
public class User : Entity, IAuditable
{
    public Guid OrganizationId { get; set; }
    public Guid HomeChapterId { get; set; }

    public required string DisplayName { get; set; }
    public string? Email { get; set; }
    public string? AvatarUrl { get; set; }
    public AppRole Role { get; set; } = AppRole.Volunteer;

    // Volunteer profile
    public string? SkillTags { get; set; }
    public string? NotificationPreferences { get; set; }

    // Navigation
    public Organization Organization { get; set; } = null!;
    public Chapter HomeChapter { get; set; } = null!;
    public ICollection<LinkedIdentity> LinkedIdentities { get; set; } = [];
    public RewardAccount? RewardAccount { get; set; }
    public ICollection<AvailabilityWindow> AvailabilityWindows { get; set; } = [];
    public ICollection<TaskInstance> AssignedTasks { get; set; } = [];
}

