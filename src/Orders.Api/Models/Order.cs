namespace Orders.Api.Models;

public sealed class Order
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public decimal Amount { get; set; }
    public OrderStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public enum OrderStatus
{
    Created,
    Processing,
    Completed,
    Cancelled
}
