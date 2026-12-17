using Transportation_Management_System_Tracking_Service_REST_API.Models.Enums;

namespace Transportation_Management_System_Tracking_Service_REST_API.DTOs.Events
{
    public sealed record TrackingEventPublishedEvent(
        Guid OrderId,
        TrackingEventType TrackingStatus,
        string? Description,
        double? Latitude,
        double? Longitude
    ) : TMSTrackingEvent("TRACKING_EVENT_PUBLISHED");
}
