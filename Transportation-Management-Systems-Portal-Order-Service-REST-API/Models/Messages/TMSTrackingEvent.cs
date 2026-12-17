namespace Transportation_Management_Systems_Portal_Order_Service_REST_API.Models.Messages
{
    public abstract record TMSTrackingEvent
    {
        public Guid EventId { get; init; }

        public string EventType { get; init; } = string.Empty;

        public DateTime Timestamp { get; init; }
    }
}
