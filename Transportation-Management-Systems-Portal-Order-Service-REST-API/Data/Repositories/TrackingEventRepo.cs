using Microsoft.EntityFrameworkCore;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Data.Interfaces;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Models;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Models.Enums;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Models.Messages;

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

        public async Task UpdateTrackingEvent(Guid orderId, PositionUpdatedEvent eventPublished)
        {
            if (orderId == Guid.Empty || eventPublished.OrderId != orderId)
            {
                throw new ArgumentException(
                    "The tracking event must contain the supplied order ID.",
                    nameof(orderId)
                );
            }

            var orderExists = await _dbContext.Orders.AnyAsync(order => order.Id == orderId);
            if (!orderExists)
            {
                _logger.LogWarning("Cannot save position update because order {OrderId} does not exist.", orderId);
                return;
            }

            var trackingEvent = await _dbContext.TrackingEvents
                .Where(trackingEvent =>
                    trackingEvent.OrderId == orderId
                    && trackingEvent.EventType == TrackingEventType.PositionUpdate
                )
                .OrderByDescending(trackingEvent => trackingEvent.Timestamp)
                .FirstOrDefaultAsync();

            if (trackingEvent == null)
            {
                trackingEvent = new TrackingEvent
                {
                    OrderId = orderId,
                    EventType = TrackingEventType.PositionUpdate
                };
                await _dbContext.TrackingEvents.AddAsync(trackingEvent);
            }
            else if (trackingEvent.Timestamp > eventPublished.Timestamp)
            {
                _logger.LogInformation(
                    "Ignoring stale position update for order {OrderId} at {Timestamp}.",
                    orderId,
                    eventPublished.Timestamp
                );
                return;
            }

            trackingEvent.Description = eventPublished.Description;
            trackingEvent.Latitude = eventPublished.Latitude;
            trackingEvent.Longitude = eventPublished.Longitude;
            trackingEvent.Timestamp = eventPublished.Timestamp;

            await _dbContext.SaveChangesAsync();
        }
    }
}