using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Data.Interfaces;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.DTOs.Events;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Middlewares.Interfaces;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Models.Config;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Models.Enums;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Models.Messages;
using Transportation_Management_Systems_Portal_Order_Service_REST_API.Utilities;

namespace Transportation_Management_Systems_Portal_Order_Service_REST_API.Middlewares
{
    public class MqConsumer : BackgroundService
    {
        private readonly IConfiguration _configuration;
        private readonly IRabbitMQConnection _rabbitMQConnection;
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ILogger<MqConsumer> _logger;
        private readonly List<string> _activeConsumerTags = new List<string>();
        private IChannel? _channel;

        public MqConsumer(
            IConfiguration configuration,
            ILogger<MqConsumer> logger,
            IRabbitMQConnection rabbitMQConnection,
            IServiceScopeFactory serviceScopeFactory
        )
        {
            _configuration = configuration;
            _logger = logger;
            _rabbitMQConnection = rabbitMQConnection;
            _serviceScopeFactory = serviceScopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("[AMQP] Booting up MQ Consumer Engine");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var connection = await _rabbitMQConnection.GetConnectionAsync();

                    _channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

                    await InitializeMqConsumerListenerForOrderEvents(stoppingToken);
                    await InitializeMqConsumerListenerForTrackingEvents(stoppingToken);

                    _logger.LogInformation("[AMQP] Message consumers are listening.");
                    await Task.Delay(Timeout.Infinite, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "[AMQP] Consumer startup failed. Retrying connection and queue setup in 5 seconds."
                    );
                }
                finally
                {
                    if (_channel != null)
                    {
                        await _channel.DisposeAsync();
                        _channel = null;
                    }
                }

                if (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                }
            }

            _logger.LogInformation("[AMQP] Consumer background service stopped.");
        }

        private async Task InitializeMqConsumerListenerForShipmentDocuments(CancellationToken stoppingToken)
        {
            var mqConfigList = _configuration.GetSection("RabbitMqTopology:Bindings").Get<List<RabbitMQConfig>>();
            var trackingMqConfig = mqConfigList?.FirstOrDefault(config => config.Id == "shipment-document");

            await _channel!.ExchangeDeclareAsync(trackingMqConfig?.ExchangeName ?? "shipment.documents.exchange", ExchangeType.Topic, durable: true, cancellationToken: stoppingToken);
            await _channel!.QueueDeclareAsync(queue: trackingMqConfig?.QueueName ?? "tms-document-events-queue", durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
            await _channel!.QueueBindAsync(queue: trackingMqConfig?.QueueName ?? "tms-document-events-queue", exchange: trackingMqConfig?.ExchangeName ?? "shipment.documents.exchange", routingKey: "tms.document.#", cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(_channel!);

            consumer.ReceivedAsync += async (model, ea) =>
            {
                var body = ea.Body.ToArray();
                var rawJsonMessage = Encoding.UTF8.GetString(body);

                try
                {
                    using var jsonDoc = JsonDocument.Parse(rawJsonMessage);
                    var root = jsonDoc.RootElement;

                    var eventType = ReadEventType(root);
                    if (eventType != null)
                    {
                        _logger.LogInformation($"[AMQP EX-ROUTE] [{"shipment.tracking.exchange"}] Received context identifier: {eventType}");

                        // Forward deserialization targeting into our shared polymorphic handler switcher matrix
                        await RouteEventToSpecificHandlerAsync(eventType, rawJsonMessage);
                    }

                    // Explicitly acknowledge processing completion back onto the broker pipeline
                    await _channel!.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"[AMQP PROCESSING FAIL] Failure handling payload inside exchange context: {"shipment.tracking.exchange"}");

                    // Negative acknowledgement: Rolls back message onto the Docker queue safely
                    await _channel!.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
                }
            };

            await _channel!.BasicConsumeAsync(queue: trackingMqConfig?.QueueName ?? "tms-document-events-queue", autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        }

        private async Task InitializeMqConsumerListenerForOrderEvents(CancellationToken stoppingToken)
        {

            await _channel!.ExchangeDeclareAsync(exchange: "order.event.exchange", ExchangeType.Topic, durable: true, cancellationToken: stoppingToken);
            await _channel!.QueueDeclareAsync(queue: "tms-order-events-queue", durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
            await _channel!.QueueBindAsync(queue: "tms-order-events-queue", exchange: "order.event.exchange", routingKey: "tms.order.#", cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(_channel!);

            consumer.ReceivedAsync += async (model, ea) =>
            {
                var body = ea.Body.ToArray();
                var rawJsonMessage = Encoding.UTF8.GetString(body);

                try
                {
                    using var jsonDoc = JsonDocument.Parse(rawJsonMessage);
                    var root = jsonDoc.RootElement;

                    var eventType = ReadEventType(root);
                    if (eventType != null)
                    {
                        _logger.LogInformation($"[AMQP EX-ROUTE] [{"order.event.exchange"}] Received context identifier: {eventType}");

                        // Forward deserialization targeting into our shared polymorphic handler switcher matrix
                        await RouteEventToSpecificHandlerAsync(eventType, rawJsonMessage);
                    }

                    // Explicitly acknowledge processing completion back onto the broker pipeline
                    await _channel!.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"[AMQP PROCESSING FAIL] Failure handling payload inside exchange context: order.event.exchange");

                    // Negative acknowledgement: Rolls back message onto the Docker queue safely
                    await _channel!.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
                }
            };

            await _channel!.BasicConsumeAsync(queue: "tms-order-events-queue", autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        }

        private async Task InitializeMqConsumerListenerForTrackingEvents(CancellationToken stoppingToken)
        {
            await _channel!.ExchangeDeclareAsync(exchange: "shipment.tracking.exchange", ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: stoppingToken);
            await _channel!.QueueDeclareAsync(queue: "tms-order-tracking-queue", durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
            await _channel!.QueueBindAsync(queue: "tms-order-tracking-queue", exchange: "shipment.tracking.exchange", routingKey: "tms.tracking.#", cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(_channel!);

            _channel!.BasicReturnAsync += (sender, args) =>
            {
                Console.WriteLine($"[RabbitMQ RETURN] Unroutable message! ReplyCode={args.ReplyCode}, ReplyText={args.ReplyText}");
                return Task.CompletedTask;
            };

            consumer.ReceivedAsync += async (model, ea) =>
            {
                var body = ea.Body.ToArray();
                var rawJsonMessage = Encoding.UTF8.GetString(body);

                try
                {
                    using var jsonDoc = JsonDocument.Parse(rawJsonMessage);
                    var root = jsonDoc.RootElement;
                    Console.WriteLine($"Data from MQ {body}");

                    var eventType = ReadEventType(root);
                    if (eventType != null)
                    {
                        _logger.LogInformation($"[AMQP EX-ROUTE] [{"shipment.tracking.exchange"}] Received context identifier: {eventType}");

                        // Forward deserialization targeting into our shared polymorphic handler switcher matrix
                        await RouteEventToSpecificHandlerAsync(eventType, rawJsonMessage);
                    }

                    // Explicitly acknowledge processing completion back onto the broker pipeline
                    await _channel!.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"[AMQP PROCESSING FAIL] Failure handling payload inside exchange context: {"shipment.tracking.exchange"}");

                    // Negative acknowledgement: Rolls back message onto the Docker queue safely
                    await _channel!.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
                }
            };

            await _channel!.BasicConsumeAsync(queue: "tms-order-tracking-queue", autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        }

        private async Task RouteEventToSpecificHandlerAsync(string eventType, string rawJson)
        {
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
            {
                Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
            };

            switch (eventType)
            {
                case "DOCUMENT_DELETED":
                    var deleteData = JsonSerializer.Deserialize<DocumentDeletedEvent>(rawJson, options);
                    if (deleteData != null) await HandleDocumentDeletionAsync(deleteData);
                    break;

                case "DOCUMENT_CREATED":
                    var createData = JsonSerializer.Deserialize<DocumentCreatedEvent>(rawJson, options);
                    if (createData != null) await HandleDocumentCreationAsync(createData);
                    break;

                case "POSITION_UPDATED":
                    // case "PositionUpdate":
                    var positionUpdate = JsonSerializer.Deserialize<PositionUpdatedEvent>(rawJson, options);
                    if (positionUpdate != null) await HandlePositionUpdatedAsync(positionUpdate);
                    break;

                case "TRACKING_EVENT_PUBLISHED":
                    var trackingUpdate = JsonSerializer.Deserialize<TrackingEventPublishedEvent>(rawJson, options);
                    if (trackingUpdate != null) await HandleTrackingEventsAsync(trackingUpdate);
                    break;

                default:
                    _logger.LogWarning($"[AMQP ROUTER BYPASS] No message execution path mapped for type token: {eventType}");
                    break;
            }
        }

        private Task HandleDocumentDeletionAsync(DocumentDeletedEvent @event)
        {
            _logger.LogWarning($"[DELETION DETECTED] Processing background tasks for Order Reference: {@event.OrderId}");
            // SignalR hub execution context pushes go straight here!
            return Task.CompletedTask;
        }

        private Task HandleDocumentCreationAsync(DocumentCreatedEvent @event)
        {
            _logger.LogInformation($"[CREATION DETECTED] Processing task updates for file name: {@event.FileName}");
            return Task.CompletedTask;
        }

        private async Task HandlePositionUpdatedAsync(PositionUpdatedEvent @event)
        {
            _logger.LogInformation(
                "[POSITION UPDATE DETECTED] Order {OrderId} position: ({Latitude}, {Longitude})",
                @event.OrderId,
                @event.Latitude,
                @event.Longitude
            );
            await using var scope = _serviceScopeFactory.CreateAsyncScope();
            var trackingEventRepo = scope.ServiceProvider.GetRequiredService<ITrackingEventRepo>();
            await trackingEventRepo.UpdateTrackingEvent(@event.OrderId, @event);
        }

        private async Task HandleTrackingEventsAsync(TrackingEventPublishedEvent @event)
        {
            _logger.LogInformation(
                "[TRACKING EVENT DETECTED] Order {OrderId} status: {TrackingStatus}",
                @event.OrderId,
                @event.TrackingStatus
            );

            await using var scope = _serviceScopeFactory.CreateAsyncScope();
            var orderRepo = scope.ServiceProvider.GetRequiredService<IOrderRepo>();
            await orderRepo.UpdateOrderStatusById(@event.OrderId, EnumExtension.ParseFromDescription<OrderStatus>(@event.TrackingStatus.ToString()));
        }

        private static string? ReadEventType(JsonElement root)
        {
            if (
                root.TryGetProperty("eventType", out var eventType)
                || root.TryGetProperty("EventType", out eventType)
            )
            {
                return eventType.ValueKind == JsonValueKind.String ? eventType.GetString() : null;
            }

            return null;
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogWarning("[AMQP CLOSING] Detaching and cancelling active message consumers gracefully...");

            if (_channel != null)
            {
                foreach (var tag in _activeConsumerTags)
                {
                    await _channel.BasicCancelAsync(tag, cancellationToken: cancellationToken);
                }
            }

            await base.StopAsync(cancellationToken);
        }

        public override void Dispose()
        {
            _channel?.Dispose();
            base.Dispose();
        }
    }
}