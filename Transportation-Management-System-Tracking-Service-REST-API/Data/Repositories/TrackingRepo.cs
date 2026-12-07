using Microsoft.EntityFrameworkCore;
using Transportation_Management_System_Tracking_Service_REST_API.Data.Interfaces;
using Transportation_Management_System_Tracking_Service_REST_API.DTOs;
using Transportation_Management_System_Tracking_Service_REST_API.Models;
using Transportation_Management_System_Tracking_Service_REST_API.Models.Enums;

namespace Transportation_Management_System_Tracking_Service_REST_API.Data.Repositories
{
    public class TrackingRepo : ITrackingEventRepo
    {
        private readonly TMSDbContext _dbContext;

        public TrackingRepo(TMSDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<TrackingEvent?> UpsertEventAsync(
            Guid orderId,
            TrackingEventCreateDto trackingEvent
        )
        {
            var orderWithTrackingEvent = await _dbContext.Orders.FirstOrDefaultAsync(order => order.Id.Equals(orderId));

            if (orderWithTrackingEvent != null)
            {
                var trackingEventByOrderId = await _dbContext.TrackingEvents.FirstOrDefaultAsync(order => orderId.Equals(orderId));
                if (trackingEventByOrderId != null)
                {
                    trackingEventByOrderId.EventType = trackingEvent.EventType;
                    trackingEventByOrderId.Description = trackingEvent.Description;
                    trackingEventByOrderId.Latitude = trackingEvent.Latitude;
                    trackingEventByOrderId.Longitude = trackingEvent.Longitude;

                    _dbContext.TrackingEvents.Update(trackingEventByOrderId);

                    return trackingEventByOrderId;
                }
                else
                {
                    Console.WriteLine($"Tracking event with the order id of {orderId} does not exists");
                    Console.WriteLine($"Creating Tracking event with the order id of {orderId}...");

                    var newTrackingEvent = new TrackingEvent
                    {
                        OrderId = orderId,
                        Description = trackingEvent.Description,
                        Latitude = trackingEvent.Latitude,
                        Longitude = trackingEvent.Longitude,
                        EventType = trackingEvent.EventType,
                        Timestamp = DateTime.Now.ToUniversalTime()
                    };

                    await _dbContext.TrackingEvents.AddAsync(newTrackingEvent);
                    return newTrackingEvent;
                }
            }
            else
            {
                Console.WriteLine($"Order shipment id of {orderId} does not exists");
                return null;
            }
        }

        public async Task<TrackingEvent?> GetLatestPositionAsync(Guid orderId) =>
            await _dbContext
                .TrackingEvents.Where(e => e.OrderId == orderId)
                .OrderByDescending(e => e.Timestamp)
                .FirstOrDefaultAsync();

        public async Task<IEnumerable<TrackingEvent>> GetMilestoneHistoryEventAsync(Guid orderId) =>
            await _dbContext
                .TrackingEvents.Where(trackingEvent =>
                    trackingEvent.OrderId == orderId
                    && trackingEvent.EventType != TrackingEventType.PositionUpdate
                )
                .OrderBy(trackingEvent => trackingEvent.Timestamp)
                .ToListAsync();

        public async Task<IEnumerable<TrackingEvent>> GetTrackingEventHistoryAsync(Guid orderId) =>
            await _dbContext
                .TrackingEvents.Where(trackingEvent =>
                    trackingEvent.OrderId == orderId
                    && trackingEvent.Latitude != null
                    && trackingEvent.Longitude != null
                )
                .OrderBy(trackingEvent => trackingEvent.Timestamp)
                .ToListAsync();

        public async Task<bool> SaveChangesAsync()
        {
            return (await _dbContext.SaveChangesAsync()) > 0;
        }
    }
}
