using AzureBackend.Application.Commands.PlaceOrder;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace AzureBackend.Function;

public class PlaceOrderFunction
{
    private readonly ILogger<PlaceOrderFunction> _logger;
    private readonly IMediator _mediator;

    public PlaceOrderFunction(ILogger<PlaceOrderFunction> logger, IMediator mediator)
    {
        _logger = logger;
        _mediator = mediator;
    }

    [Function("PlaceOrder")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequest req)
    {
        var userClaims = req.HttpContext.User;
        if (userClaims == null || !userClaims.Identity.IsAuthenticated)
        {
            return new UnauthorizedResult();
        }

        string userId = userClaims.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;


        var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
        var orderDto = JsonSerializer.Deserialize<OrderDto>(requestBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        var command = new PlaceOrderCommand(userId, orderDto.ProductId, orderDto.Quantity);
        string orderId = await _mediator.Send(command);

        _logger.LogInformation("Order {OrderId} queued for processing.", orderId);

        return new AcceptedResult(string.Empty, new { Message = "Order accepted", OrderId = orderId });
    }
}

public class OrderDto
{
    public string ProductId { get; set; } = string.Empty;
    public int Quantity { get; set; }
}