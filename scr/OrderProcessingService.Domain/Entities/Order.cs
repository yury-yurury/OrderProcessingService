namespace OrderProcessingService.Domain.Entities;

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public decimal TotalAmount { get; set; }
    public bool Processed { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public decimal? TaxAmount { get; set; }
    public decimal? TotalWithTax { get; set; }
}
