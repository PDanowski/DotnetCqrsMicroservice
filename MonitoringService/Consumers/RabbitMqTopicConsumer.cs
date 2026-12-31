using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MonitoringService.Commands;
using MonitoringService.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MonitoringService.Consumers;

public sealed class RabbitMqTopicConsumer(
    IConnection connection,
    ProcessDeviceChangedCommandHandler processDeviceChanged,
    ProcessMonitoringCommandHandler processMonitoring,
    ILogger<RabbitMqTopicConsumer> logger) : BackgroundService
{
    private const string DevicesExchange = "devices-topic";
    private const string MonitoringExchange = "monitoring-topic";
    private const string QueueName = "monitoring-service";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.ExchangeDeclareAsync(
            DevicesExchange,
            ExchangeType.Topic,
            durable: true,
            cancellationToken: stoppingToken
        );
        await channel.ExchangeDeclareAsync(
            MonitoringExchange,
            ExchangeType.Topic,
            durable: true,
            cancellationToken: stoppingToken
        );
        await channel.QueueDeclareAsync(
            QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken
        );
        await channel.QueueBindAsync(
            QueueName,
            DevicesExchange,
            "device.created",
            cancellationToken: stoppingToken
        );
        await channel.QueueBindAsync(
            QueueName,
            DevicesExchange,
            "device.updated",
            cancellationToken: stoppingToken
        );
        await channel.QueueBindAsync(
            QueueName,
            MonitoringExchange,
            "#",
            cancellationToken: stoppingToken
        );
        await channel.BasicQosAsync(0, 1, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                await ProcessMessageAsync(delivery, stoppingToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (JsonException exception)
            {
                logger.LogWarning(
                    exception,
                    "Discarding malformed message from exchange {Exchange}.",
                    delivery.Exchange
                );
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (InvalidDataException exception)
            {
                logger.LogWarning(
                    exception,
                    "Discarding invalid message from exchange {Exchange}.",
                    delivery.Exchange
                );
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                logger.LogDebug("Stopping message processing during service shutdown.");
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Failed to process message from exchange {Exchange}; requeueing.",
                    delivery.Exchange
                );
                await channel.BasicNackAsync(
                    delivery.DeliveryTag,
                    multiple: false,
                    requeue: true,
                    stoppingToken
                );
            }
        };

        await channel.BasicConsumeAsync(
            QueueName,
            autoAck: false,
            consumer,
            cancellationToken: stoppingToken
        );

        await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
    }

    private async Task ProcessMessageAsync(BasicDeliverEventArgs delivery, CancellationToken cancellationToken)
    {
        if (delivery.Exchange == DevicesExchange)
        {
            var message = JsonSerializer.Deserialize<DeviceChangedMessage>(delivery.Body.Span, JsonOptions)
                ?? throw new InvalidDataException("Device-change message body is empty.");
            await processDeviceChanged.HandleAsync(
                new ProcessDeviceChangedCommand(message),
                cancellationToken
            );
            return;
        }

        if (delivery.Exchange == MonitoringExchange)
        {
            var message = JsonSerializer.Deserialize<MonitoringMessage>(delivery.Body.Span, JsonOptions)
                ?? throw new InvalidDataException("Monitoring message body is empty.");
            await processMonitoring.HandleAsync(
                new ProcessMonitoringCommand(message),
                cancellationToken
            );
            return;
        }

        throw new InvalidDataException($"Message received from unexpected exchange '{delivery.Exchange}'.");
    }
}
