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
    private int _completed;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false,
            autoDelete: false, cancellationToken: stoppingToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false,
            cancellationToken: stoppingToken);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            TaskMessage? task;
            try
            {
                task = JsonSerializer.Deserialize<TaskMessage>(delivery.Body.Span);
            }
            catch (JsonException)
            {
                task = null;
            }

            if (task is null || string.IsNullOrWhiteSpace(task.TaskId) || string.IsNullOrWhiteSpace(task.TaskName))
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
                logger.LogWarning("[{Worker}] Thong diep hong -> nack, requeue=false", _name);
                return;
            }

            if (task.TaskName.StartsWith("tam-thoi ", StringComparison.OrdinalIgnoreCase) && !delivery.Redelivered)
            {
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
                logger.LogWarning("[{Worker}] {Id} loi tam thoi -> nack, requeue=true", _name, task.TaskId);
                return;
            }

            logger.LogInformation("[{Worker}] Nhan {Id}: {Task}{Redelivery} -> dang xu ly 2s...",
                _name, task.TaskId, task.TaskName, delivery.Redelivered ? " (GIAO LAI)" : "");
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
            logger.LogInformation("[{Worker}] Xong {Id} -> ack. Tong da xu ly: {Count}", _name, task.TaskId, ++_completed);
        };

        await channel.BasicConsumeAsync(QueueNames.TaskQueue, autoAck: false,
            consumer: consumer, cancellationToken: stoppingToken);
        logger.LogInformation("[{Worker}] Dang lang nghe {Queue} tren kenh {Channel}.",
            _name, QueueNames.TaskQueue, channel.ChannelNumber);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
