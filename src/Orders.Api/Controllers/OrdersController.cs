using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orders.Api.Data;
using Orders.Api.Data.Entities;
using Orders.Api.Enums;
using Orders.Api.Models.Requests;

namespace Orders.Api.Controllers;

[ApiController]
[Route("orders")]
public sealed class OrdersController(OrdersDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Order>> Create(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (request.CustomerId == Guid.Empty || request.Amount <= 0)
        {
            var errors = new Dictionary<string, string[]>();

            if (request.CustomerId == Guid.Empty)
                errors[nameof(request.CustomerId)] = ["CustomerId is required."];
            if (request.Amount <= 0)
                errors[nameof(request.Amount)] = ["Amount must be greater than zero."];

            return BadRequest(new ValidationProblemDetails(errors));
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            Amount = request.Amount,
            Status = OrderStatus.Created,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Order>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        return order is null ? NotFound() : Ok(order);
    }
}
