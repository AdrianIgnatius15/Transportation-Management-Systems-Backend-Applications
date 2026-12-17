using Transportation_Management_Systems_Portal_Order_Service_REST_API.Models.Enums;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Models.Messages;

namespace Transportation_Management_Systems_Portal_Order_Service_REST_API.DTOs.Events
{
    public sealed record TrackingEventPublishedEvent(
        Guid OrderId,
        TrackingEventType TrackingStatus,
        string? Description,
        double? Latitude,
        double? Longitude
    ) : TMSTrackingEvent;
}
