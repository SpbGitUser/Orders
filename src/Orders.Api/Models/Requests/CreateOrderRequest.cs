namespace Orders.Api.Models.Requests;

public sealed record CreateOrderRequest(Guid CustomerId, decimal Amount);
