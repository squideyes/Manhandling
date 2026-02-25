using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// Single org-wide reward balance for a user.
/// Points accumulate across all chapters.
/// </summary>
public class RewardAccount : Entity
{
    public Guid UserId { get; set; }
    public int TotalPoints { get; set; }
    public int AvailablePoints { get; set; }

    /// <summary>
    /// JSON array of badge identifiers the user has earned.
    /// </summary>
    public string? Badges { get; set; }

    // Navigation
    public User User { get; set; } = null!;
    public ICollection<FulfillmentOrder> FulfillmentOrders { get; set; } = [];
}

