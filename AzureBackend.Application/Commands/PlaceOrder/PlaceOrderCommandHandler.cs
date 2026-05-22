using AzureBackend.Application.Interfaces;
using AzureBackend.Domain;
using MediatR;

namespace AzureBackend.Application.Commands.PlaceOrder;

public class PlaceOrderCommandHandler : IRequestHandler<PlaceOrderCommand, string>
{
    private readonly IAppDbContext _dbContext;

    public PlaceOrderCommandHandler(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    public async Task<string> Handle(PlaceOrderCommand request, CancellationToken cancellationToken)
    {
        string orderId = Guid.NewGuid().ToString();

        var newOrder = new Order
        {
            Id = orderId,
            UserId = request.UserId,
            ProductId = request.ProductId,
            Quantity = request.Quantity,
            Status = "Pending"
        };

        _dbContext.Orders.Add(newOrder);
        await _dbContext.SaveChangesAsync(cancellationToken);


        return orderId;
    }
}
