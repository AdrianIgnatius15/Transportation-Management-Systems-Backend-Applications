namespace Transportation_Management_System_Tracking_Service_REST_API.DTOs.Events
{
    public sealed record PositionUpdatedEvent(
        Guid OrderId,
        string? Description,
        double? Latitude,
        double? Longitude
    ) : TMSTrackingEvent("POSITION_UPDATED");
}
