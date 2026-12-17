using Microsoft.EntityFrameworkCore;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Data.Interfaces;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.DTOs.Events;

namespace Transportation_Management_Systems_Portal_Order_Service_REST_API.Data.Repositories
{
    public class TrackingEventRepo : ITrackingEventRepo
    {
        private readonly TMSDbContext _dbContext;
        private readonly ILogger<TrackingEventRepo> _logger;

        public TrackingEventRepo(TMSDbContext dbContext, ILogger<TrackingEventRepo> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task UpdateTrackingEvent(Guid orderId, TrackingEventPublishedEvent eventPublished)
        {
            var trackingEvent = await _dbContext.TrackingEvents.FirstOrDefaultAsync(trackingEvent => trackingEvent.OrderId.Equals(orderId));
            if (trackingEvent != null)
            {
                _logger.LogInformation("Found the tracking event associated to the order ID");
                trackingEvent.Description = eventPublished.Description;
                trackingEvent.EventType = eventPublished.TrackingStatus;
                trackingEvent.Latitude = eventPublished.Latitude;
                trackingEvent.Longitude = eventPublished.Longitude;
                trackingEvent.OrderId = eventPublished.OrderId;
                trackingEvent.Timestamp = eventPublished.Timestamp;

                _dbContext.TrackingEvents.Update(trackingEvent);
                await _dbContext.SaveChangesAsync();
            }
        }
    }
}