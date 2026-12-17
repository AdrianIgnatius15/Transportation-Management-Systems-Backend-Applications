namespace Transportation_Management_Systems_Portal_Order_Service_REST_API.Models.Messages
{
    public sealed record PositionUpdatedEvent(
        Guid OrderId,
        string? Description,
        double? Latitude,
        double? Longitude
    ) : TMSTrackingEvent;
}
