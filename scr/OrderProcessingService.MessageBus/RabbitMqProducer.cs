using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using System.Text;

namespace OrderProcessingService.MessageBus;

public class RabbitMqProducer : IMessageQueueProducer, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<RabbitMqProducer> _logger;
    private readonly string _queueName;

    public RabbitMqProducer(IConfiguration config, ILogger<RabbitMqProducer> logger)
    {
        _logger = logger;

        var factory = new ConnectionFactory
        {
            HostName = config["RabbitMQ:Host"] ?? string.Empty,
            UserName = config["RabbitMQ:User"] ?? string.Empty,
            Password = config["RabbitMQ:Password"] ?? string.Empty,
            DispatchConsumersAsync = true
        };

        _queueName = config["RabbitMQ:Queue"] ?? string.Empty;

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.QueueDeclare(_queueName, durable: true, exclusive: false, autoDelete: false);
    }

    public void Enqueue(int orderId)
    {
        var body = Encoding.UTF8.GetBytes(orderId.ToString());
        _channel.BasicPublish(exchange: "", routingKey: _queueName, basicProperties: null, body: body);
        _logger.LogInformation($"Enqueued order {orderId}");
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}
