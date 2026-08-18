using Microsoft.EntityFrameworkCore;
using Orders.Api.Data.Entities;

namespace Orders.Api.Data;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<Order>();
        order.ToTable("orders");
        order.HasKey(x => x.Id);
        order.Property(x => x.Amount).HasPrecision(18, 2);
        order.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        order.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");
        order.HasIndex(x => x.CustomerId);
    }
}
