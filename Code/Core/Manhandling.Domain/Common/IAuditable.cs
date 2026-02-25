namespace Manhandling.Domain.Common;

/// <summary>
/// Marker interface for entities that participate in audit logging.
/// </summary>
public interface IAuditable
{
    Guid Id { get; }
}

