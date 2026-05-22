using Azure.Storage.Queues;
using AzureBackend.Infrastructure.Data;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace AzureBackend.Function;

public class ProcessInventoryFunction
{
    private readonly ILogger<ProcessInventoryFunction> _logger;
    private readonly AppDbContext _dbContext;
    private readonly QueueClient _pdfQueueClient;

    public ProcessInventoryFunction(
        ILogger<ProcessInventoryFunction> logger,
        AppDbContext dbContext,
        [FromKeyedServices("PdfQueue")] QueueClient pdfQueueClient)
    {
        _logger = logger;
        _dbContext = dbContext;
        _pdfQueueClient = pdfQueueClient;
    }

    [Function("ProcessInventory")]
    public async Task Run([QueueTrigger("orders-to-process", Connection = "AzureWebJobsStorage")] string queueMessage)
    {
        _logger.LogInformation("Inventory worker triggered by message: {Message}", queueMessage);

        var eventData = JsonSerializer.Deserialize<OrderEvent>(queueMessage, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (eventData == null || string.IsNullOrEmpty(eventData.OrderId))
        {
            _logger.LogError("Invalid queue message received.");
            return;
        }

        var order = await _dbContext.Orders.FindAsync(eventData.OrderId);
        if (order == null)
        {
            _logger.LogError("Order {OrderId} not found in database.", eventData.OrderId);
            return;
        }


        order.Status = "Inventory_Confirmed";
        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Inventory confirmed. Order {OrderId} updated in SQL.", order.Id);

        var nextMessage = JsonSerializer.Serialize(new { OrderId = order.Id });
        await _pdfQueueClient.SendMessageAsync(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(nextMessage)));

        _logger.LogInformation("Order {OrderId} sent to PDF generation queue.", order.Id);
    }
}

public class OrderEvent
{
    public string OrderId { get; set; } = string.Empty;
    public string ProductId { get; set; } = string.Empty;
}