using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderProcessingService.Contracts.Dtos;
using OrderProcessingService.Domain;
using OrderProcessingService.Domain.Entities;
using OrderProcessingService.MessageBus;

namespace OrderProcessingService.Business.Services;

public class OrderService : IOrderService
{
    private readonly OrdersDbContext _db;
    private readonly IMessageQueueProducer _queue;
    private readonly ILogger<OrderService> _logger;

    public OrderService(OrdersDbContext db, IMessageQueueProducer queue, ILogger<OrderService> logger)
    {
        _db = db;
        _queue = queue;
        _logger = logger;
    }

    public async Task<OrderAcceptedDto> SubmitAsync(OrderCreateDto dto, CancellationToken ct)
    {
        if (dto is null || dto.Items is null || dto.Items.Count == 0)
            throw new ArgumentException("Items are required.", nameof(dto));

        var productIds = dto.Items.Select(i => i.ProductId).Distinct().ToList();

        var products = await _db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToListAsync(ct);

        if (products.Count != productIds.Count)
            throw new InvalidOperationException("Some products not found.");

        var order = new Order
        {
            CustomerId = dto.CustomerId,
            Processed = false
        };

        foreach (var it in dto.Items)
        {
            var product = products.First(p => p.Id == it.ProductId);
            order.Items.Add(new OrderItem
            {
                Order = order,
                ProductId = product.Id,
                Quantity = it.Quantity,
                UnitPrice = product.Price
            });
        }

        order.TotalAmount = order.Items.Sum(x => x.UnitPrice * x.Quantity);

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        _queue.Enqueue(order.Id);
        _logger.LogInformation($"Order {order.Id} queued");

        return new OrderAcceptedDto(order.Id);
    }

    public async Task<long> GetProcessedCountAsync(CancellationToken ct)
    {
        return await _db.Orders
            .CountAsync(x => x.Processed);
    }
}
