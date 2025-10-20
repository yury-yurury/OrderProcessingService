using Microsoft.EntityFrameworkCore;
using OrderProcessingService.Domain.Entities;

namespace OrderProcessingService.Domain
{
    public class OrdersDbContext : DbContext
    {
        public OrdersDbContext(DbContextOptions<OrdersDbContext> options) : base(options) { }

        public DbSet<Product> Products => Set<Product>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var product = modelBuilder.Entity<Product>();
            product.ToTable("products");
            product.HasKey(x => x.Id);
            product.Property(x => x.Sku).HasMaxLength(64).IsRequired();
            product.Property(x => x.Name).HasMaxLength(256).IsRequired();
            product.Property(x => x.Price).HasPrecision(18, 2).IsRequired();

            var order = modelBuilder.Entity<Order>();
            order.ToTable("orders");
            order.HasKey(x => x.Id);
            order.Property(x => x.CustomerId).IsRequired();
            order.Property(x => x.TotalAmount).HasPrecision(18, 2).IsRequired();
            order.Property(x => x.TaxAmount).HasPrecision(18, 2);
            order.Property(x => x.TotalWithTax).HasPrecision(18, 2);
            order.Property(x => x.Processed).HasDefaultValue(false);

            var orderItem = modelBuilder.Entity<OrderItem>();
            orderItem.ToTable("order_items");
            orderItem.HasKey(x => new { x.OrderId, x.ProductId });
            orderItem.Property(x => x.Quantity).IsRequired();
            orderItem.Property(x => x.UnitPrice).HasPrecision(18, 2).IsRequired();

            orderItem.HasOne(x => x.Order)
              .WithMany(o => o.Items)
              .HasForeignKey(x => x.OrderId)
              .OnDelete(DeleteBehavior.Cascade);

            orderItem.HasOne(x => x.Product)
              .WithMany()
              .HasForeignKey(x => x.ProductId)
              .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
