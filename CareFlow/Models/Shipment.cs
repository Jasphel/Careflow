namespace CareFlow.Models;

public sealed class Shipment
{
    public string TrackingNumber { get; init; } = string.Empty;
    public string Origin { get; init; } = string.Empty;
    public string Destination { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTimeOffset LastUpdatedUtc { get; init; }
}
