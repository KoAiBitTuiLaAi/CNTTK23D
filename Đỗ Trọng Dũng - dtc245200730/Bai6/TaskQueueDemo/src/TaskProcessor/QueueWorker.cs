using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace TaskProcessor;

// Host gọi ExecuteAsync khi khởi động và hủy stoppingToken khi dừng.
public sealed class QueueWorker(IConnection connection, IConfiguration configuration, ILogger<QueueWorker> logger)
    : BackgroundService
{
    private readonly string _name = configuration["Worker:Name"] ?? "W1";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false,
            autoDelete: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            var task = JsonSerializer.Deserialize<TaskMessage>(delivery.Body.Span);
            if (task is null)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                return;
            }

            logger.LogInformation("[{Worker}] Nhan {Id}: {Task}", _name, task.TaskId, task.TaskName);
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
            logger.LogInformation("[{Worker}] Xong {Id} -> ack", _name, task.TaskId);
        };

        await channel.BasicConsumeAsync(QueueNames.TaskQueue, autoAck: false,
            consumer: consumer, cancellationToken: stoppingToken);
        logger.LogInformation("[{Worker}] Dang lang nghe {Queue} tren kenh {Channel}.",
            _name, QueueNames.TaskQueue, channel.ChannelNumber);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
