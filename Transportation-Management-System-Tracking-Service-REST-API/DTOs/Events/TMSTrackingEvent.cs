namespace Transportation_Management_System_Tracking_Service_REST_API.DTOs.Events
{
    public abstract record TMSTrackingEvent(string EventType)
    {
        public Guid EventId { get; init; } = Guid.NewGuid();

        public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    }
}
