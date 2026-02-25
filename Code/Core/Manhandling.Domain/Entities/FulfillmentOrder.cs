using Manhandling.Domain.Common;

namespace Manhandling.Domain.Entities;

/// <summary>
/// A physical swag shipment redeemed from reward points.
/// </summary>
public class FulfillmentOrder : Entity
{
    public Guid RewardAccountId { get; set; }
    public required string ItemDescription { get; set; }
    public int PointsCost { get; set; }

    public required string Status { get; set; }
    public string? ShippingAddress { get; set; }
    public string? TrackingNumber { get; set; }
    public DateTimeOffset OrderedAt { get; set; }
    public DateTimeOffset? ShippedAt { get; set; }

    // Navigation
    public RewardAccount RewardAccount { get; set; } = null!;
}

