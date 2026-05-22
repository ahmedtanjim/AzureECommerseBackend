using MediatR;

namespace AzureBackend.Application.Commands.PlaceOrder;

public record PlaceOrderCommand(string UserId, string ProductId, int Quantity) : IRequest<string>;
