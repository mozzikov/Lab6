using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace ApplicationService.Services;

public class RabbitMqPublisher
{
    private readonly IConfiguration _config;
    private readonly ILogger<RabbitMqPublisher> _logger;

    public RabbitMqPublisher(IConfiguration config, ILogger<RabbitMqPublisher> logger)
    {
        _config = config;
        _logger = logger;
    }

    public void Publish<T>(string queue, T message)
    {
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _config["RabbitMQ:Host"] ?? "rabbitmq",
                Port = int.Parse(_config["RabbitMQ:Port"] ?? "5672")
            };
            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();
            channel.QueueDeclare(queue, durable: true, exclusive: false, autoDelete: false);
            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
            var props = channel.CreateBasicProperties();
            props.Persistent = true;
            channel.BasicPublish("", queue, props, body);
            _logger.LogInformation("Published message to queue {Queue}", queue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish to RabbitMQ");
        }
    }
}
