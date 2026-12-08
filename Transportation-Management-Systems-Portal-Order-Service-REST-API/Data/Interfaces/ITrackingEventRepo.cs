using Transportation_Management_Systems_Portal_Order_Service_REST_API.DTOs.Events;

namespace Transportation_Management_Systems_Portal_Order_Service_REST_API.Data.Interfaces
{
    public interface ITrackingEventRepo
    {
        Task UpdateTrackingEvent(Guid orderId, TrackingEventPublishedEvent eventPublished);
    }
}