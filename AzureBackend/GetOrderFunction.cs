using AzureBackend.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace AzureBackend;

public class GetOrderFunction
{
    private readonly ILogger<GetOrderFunction> _logger;
    private readonly AppDbContext _appDbContext;

    public GetOrderFunction(ILogger<GetOrderFunction> logger, AppDbContext appDbContext)
    {
        _logger = logger;
        _appDbContext = appDbContext;
    }

    [Function("GetOrder")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "Orders/{OrderId}")] HttpRequest req, string orderId)
    {
        _logger.LogInformation("Attempting to retrieve order {OrderId}", orderId);

        if (string.IsNullOrWhiteSpace(orderId))
        {
            return new BadRequestObjectResult("Order ID cannot be empty.");
        }

        var order = await _appDbContext.Orders.FindAsync(orderId);
        if (order == null)
        {
            _logger.LogWarning("Order {OrderId} not found", orderId);
            return new NotFoundObjectResult($"Order with- ID {orderId} not found.");
        }

        _logger.LogInformation("Order {OrderId} retrieved successfully", orderId);
        return new OkObjectResult(order);


    }
}
