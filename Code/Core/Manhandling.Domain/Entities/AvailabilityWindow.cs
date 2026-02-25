using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// A recurring or one-off time window when a volunteer is available.
/// </summary>
public class AvailabilityWindow : Entity
{
    public Guid UserId { get; set; }
    public required DayOfWeek DayOfWeek { get; set; }
    public required TimeOnly StartTime { get; set; }
    public required TimeOnly EndTime { get; set; }

    /// <summary>
    /// IANA time zone (e.g., "America/New_York"). Falls back to chapter time zone.
    /// </summary>
    public string? TimeZone { get; set; }

    // Navigation
    public User User { get; set; } = null!;
}

