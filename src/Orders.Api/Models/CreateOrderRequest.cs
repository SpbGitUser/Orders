namespace Orders.Api.Models;

public sealed record CreateOrderRequest(Guid CustomerId, decimal Amount);
