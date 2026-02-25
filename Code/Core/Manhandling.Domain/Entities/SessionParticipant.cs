using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// A volunteer who attended or is registered for a session.
/// </summary>
public class SessionParticipant : Entity
{
    public Guid SessionId { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset? JoinedAt { get; set; }
    public DateTimeOffset? LeftAt { get; set; }

    // Navigation
    public Session Session { get; set; } = null!;
    public User User { get; set; } = null!;
}

