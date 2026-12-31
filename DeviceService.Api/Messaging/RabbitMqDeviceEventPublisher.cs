using System.Text.Json;
using RabbitMQ.Client;

namespace DeviceService.Api.Messaging;

public sealed class RabbitMqDeviceEventPublisher(IConnection connection) : IDeviceEventPublisher
{
    private const string ExchangeName = "devices-topic";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task PublishAsync(DeviceChangedEvent deviceEvent, CancellationToken cancellationToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(
            ExchangeName,
            ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken
        );

        var body = JsonSerializer.SerializeToUtf8Bytes(deviceEvent, JsonOptions);
        var properties = new BasicProperties { DeliveryMode = DeliveryModes.Persistent };
        await channel.BasicPublishAsync(
            exchange: ExchangeName,
            routingKey: deviceEvent.EventType,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken
        );
    }
}
