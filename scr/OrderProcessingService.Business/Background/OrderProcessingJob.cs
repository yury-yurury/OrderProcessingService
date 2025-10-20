using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderProcessingService.Domain;
using OrderProcessingService.Domain.Entities;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;
using System.Text;

namespace OrderProcessingService.Business.Background;

public class OrderProcessingJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OrderProcessingJob> _logger;
    private IConnection? _connection;
    private IModel? _channel;
    private string _queueName = string.Empty;

    public OrderProcessingJob(IServiceScopeFactory scopeFactory, ILogger<OrderProcessingJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var cfg = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var _queueName = cfg["RabbitMQ:Queue"] ?? string.Empty;

        var factory = new ConnectionFactory
        {
            HostName = cfg["RabbitMQ:Host"] ?? string.Empty,
            UserName = cfg["RabbitMQ:User"] ?? string.Empty,
            Password = cfg["RabbitMQ:Password"] ?? string.Empty,
            DispatchConsumersAsync = true
        };

        var attempts = 0;
        const int max = 10;

        while (true)
        {
            try
            {
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.QueueDeclare(_queueName, durable: true, exclusive: false, autoDelete: false);
                _channel.BasicQos(0, 1, false);
                _logger.LogInformation($"RabbitMQ connected to {factory.HostName}. Queue '{_queueName}' is ready.");
                break;
            }
            catch (BrokerUnreachableException ex) when (++attempts < max)
            {
                _logger.LogWarning(ex, $"RabbitMQ not ready. Retry {attempts}/{max}...", attempts, max);
                Thread.Sleep(TimeSpan.FromSeconds(Math.Min(30, 2 * attempts)));
            }
        }

        return base.StartAsync(cancellationToken);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_channel is null) return Task.CompletedTask;

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, ea) =>
        {
            try
            {
                var content = Encoding.UTF8.GetString(ea.Body.ToArray());
                if (!int.TryParse(content, out int orderId))
                {
                    _logger.LogWarning($"Invalid message content: {content}");
                    _channel!.BasicAck(ea.DeliveryTag, false);
                    return;
                }

                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();

                var order = await db.Orders
                    .Include(o => o.Items)
                    .ThenInclude(oi => oi.Product)
                    .FirstOrDefaultAsync(o => o.Id == orderId, stoppingToken);

                if (order is null)
                {
                    _logger.LogWarning("Order {OrderId} not found", orderId);
                    _channel!.BasicAck(ea.DeliveryTag, false);
                    return;
                }

                if (!order.Processed)
                {
                    ApplyTax(order);

                    order.Processed = true;
                    order.ProcessedAt = DateTime.UtcNow;

                    await db.SaveChangesAsync(stoppingToken);

                    _logger.LogInformation($"Order {orderId} processed. TotalWithTax={order.TotalWithTax}");
                }
                else
                {
                    _logger.LogInformation($"Order {orderId} already processed");
                }

                _channel!.BasicAck(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while processing message");
            }
        };

        _channel.BasicQos(0, 1, false);
        _channel.BasicConsume(queue: _queueName, autoAck: false, consumer: consumer);
        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }

    private static void ApplyTax(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        const decimal taxRate = 0.10m;
        var tax = decimal.Round(order.TotalAmount * taxRate, 2, MidpointRounding.AwayFromZero);

        order.TaxAmount = tax;
        order.TotalWithTax = order.TotalAmount + tax;
    }
}