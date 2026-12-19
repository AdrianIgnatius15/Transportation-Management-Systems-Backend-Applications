using System.Text.Json;
using System.Text.Json.Serialization;
using RabbitMQ.Client;
using Transportation_Management_System_Tracking_Service_REST_API.DTOs.Events;
using Transportation_Management_System_Tracking_Service_REST_API.Middlewares.Interfaces;
using Transportation_Management_System_Tracking_Service_REST_API.Models.Config;

namespace Transportation_Management_System_Tracking_Service_REST_API.Middlewares
{
    public class MqProducer : IMQProducer
    {
        private readonly IRabbitMQConnection _mQConnection;
        public MqProducer(IRabbitMQConnection mQConnection)
        {
            _mQConnection = mQConnection;
        }

        public async Task SendTrackingEventAsync(TMSTrackingEvent trackingEvent)
        {
            var connection = await _mQConnection.GetConnectionAsync();
            using var channel = await connection.CreateChannelAsync();

            await channel.ExchangeDeclareAsync(
                exchange: "shipment.tracking.exchange",
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false
            );
            await channel.QueueDeclareAsync(
                queue: "tms-order-tracking-queue",
                durable: true,
                exclusive: false,
                autoDelete: false
            );
            await channel.QueueBindAsync(
                queue: "tms-order-tracking-queue",
                exchange: "shipment.tracking.exchange",
                routingKey: "tms.tracking.#"
            );

            var routingKey = trackingEvent switch
            {
                PositionUpdatedEvent => "tms.tracking.position.updated",
                TrackingEventPublishedEvent => "tms.tracking.status.changed",
                _ => throw new ArgumentOutOfRangeException(
                    nameof(trackingEvent),
                    trackingEvent.GetType(),
                    "Unsupported tracking event type."
                )
            };

            var messageToSend = JsonSerializer.Serialize(
                trackingEvent,
                trackingEvent.GetType(),
                serializerOptions
            );

            await channel.BasicPublishAsync(
                exchange: "shipment.tracking.exchange",
                routingKey: routingKey,
                mandatory: true,
                body: System.Text.Encoding.UTF8.GetBytes(messageToSend)
            );
        }

        private static readonly JsonSerializerOptions serializerOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
        };
    }
}