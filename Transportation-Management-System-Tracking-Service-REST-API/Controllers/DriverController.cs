using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Transportation_Management_System_Tracking_Service_REST_API.Data.Interfaces;
using Transportation_Management_System_Tracking_Service_REST_API.DTOs;

namespace Transportation_Management_System_Tracking_Service_REST_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DriverController : ControllerBase
    {
        private readonly ITrackingEventRepo _trackingEventRepo;

        public DriverController(ITrackingEventRepo trackingEventRepo)
        {
            _trackingEventRepo = trackingEventRepo;
        }

        [HttpPut("update-order-shipment-event/{id}")]
        // [Authorize(Policy = "ShipperOrReceiverOrDriverOrBasicAuth")]
        public async Task<ActionResult> UpdateOrderShipmentTrackingEvent(Guid id, [FromBody] TrackingEventCreateDto trackingEventCreateDto)
        {
            if (id == Guid.Empty)
            {
                return BadRequest("There is no ID of the order shipment supplied. Please send the order shipment ID");
            }
            else
            {
                var updatedTrackingEvent = await _trackingEventRepo.UpsertEventAsync(id, trackingEventCreateDto);
                if (updatedTrackingEvent == null)
                {
                    return NotFound($"Order {id} does not exist.");
                }

                await _trackingEventRepo.SaveChangesAsync();
                // Create a MQ publisher and the service for it using RabbitMQ and publish message for periodic updates of the order status.
                return NoContent();
            }
        }
    }
}