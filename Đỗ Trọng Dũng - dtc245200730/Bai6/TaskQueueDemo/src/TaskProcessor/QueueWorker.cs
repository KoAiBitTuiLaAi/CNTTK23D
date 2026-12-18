using Messaging.Contracts;
using RabbitMQ.Client;

namespace TaskProcessor;

// Lop nen do Host quan ly: Host goi ExecuteAsync khi khoi dong, huy stoppingToken khi Ctrl+C
public sealed class QueueWorker(IConnection connection, IConfiguration configuration, ILogger<QueueWorker> logger)
    : BackgroundService
{
    private readonly string _name = configuration["Worker:Name"] ?? "W1";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(QueueNames.TaskQueue, durable: true, exclusive: false,
            autoDelete: false, cancellationToken: stoppingToken);

        logger.LogInformation("[{W}] Da noi RabbitMQ, kenh so {Ch}, hang doi '{Q}'.", _name, channel.ChannelNumber, QueueNames.TaskQueue);

        // Buoc 6 se dang ky consumer o day
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
