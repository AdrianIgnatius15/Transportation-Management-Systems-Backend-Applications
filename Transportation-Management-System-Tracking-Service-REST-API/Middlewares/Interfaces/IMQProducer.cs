using Transportation_Management_System_Tracking_Service_REST_API.DTOs.Events;

namespace Transportation_Management_System_Tracking_Service_REST_API.Middlewares.Interfaces
{
    public interface IMQProducer
    {
        Task SendTrackingEventAsync(TMSTrackingEvent trackingEvent);
    }
}