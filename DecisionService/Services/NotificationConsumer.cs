using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

namespace DecisionService.Services;

public class NotificationConsumer : BackgroundService
{
    private readonly ILogger<NotificationConsumer> _logger;
    private readonly IConfiguration _config;

    public NotificationConsumer(ILogger<NotificationConsumer> logger, IConfiguration config)
    {
        _logger = logger;
        _config = config;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait for RabbitMQ to be ready
        await Task.Delay(10000, stoppingToken);

        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _config["RabbitMQ:Host"] ?? "rabbitmq",
                Port = int.Parse(_config["RabbitMQ:Port"] ?? "5672")
            };
            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();
            channel.QueueDeclare("permit_decisions", durable: true, exclusive: false, autoDelete: false);

            var consumer = new EventingBasicConsumer(channel);
            consumer.Received += (_, ea) =>
            {
                var body = Encoding.UTF8.GetString(ea.Body.ToArray());
                _logger.LogInformation("[NOTIFICATION] Received decision event: {Message}", body);
                // Here would be email/SMS/push notification logic
                channel.BasicAck(ea.DeliveryTag, false);
            };

            channel.BasicConsume("permit_decisions", autoAck: false, consumer: consumer);
            _logger.LogInformation("NotificationConsumer started, listening on 'permit_decisions' queue");

            while (!stoppingToken.IsCancellationRequested)
                await Task.Delay(1000, stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "NotificationConsumer error");
        }
    }
}
