using Orders.Api.Data.Entities;
using Orders.Api.Enums;
using Xunit;

namespace Orders.Tests;

public sealed class OrderTests
{
    [Fact]
    public void New_order_can_have_created_status()
    {
        var order = new Order { Status = OrderStatus.Created };

        Assert.Equal(OrderStatus.Created, order.Status);
    }
}
