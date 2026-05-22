using Azure.Storage.Blobs;
using AzureBackend.Function;
using AzureBackend.Infrastructure.Data;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text.Json;

namespace AzureBackend;

public class GenerateInvoiceFunction
{
    private readonly ILogger<GenerateInvoiceFunction> _logger;
    private readonly BlobServiceClient _blobServiceClient;
    private readonly AppDbContext _dbContext;

    public GenerateInvoiceFunction(ILogger<GenerateInvoiceFunction> logger, BlobServiceClient blobServiceClient, AppDbContext dbContext)
    {
        _logger = logger;
        _blobServiceClient = blobServiceClient;
        _dbContext = dbContext;

        QuestPDF.Settings.License = LicenseType.Community;
    }

    [Function("GenerateInvoice")]
    public async Task Run([QueueTrigger("pdf-generation", Connection = "AzureWebJobsStorage")] string queueMessage)
    {
        _logger.LogInformation("PDF generation worker triggered by message: {Message}", queueMessage);
        var eventData = JsonSerializer.Deserialize<OrderEvent>(queueMessage, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (eventData == null || string.IsNullOrEmpty(eventData.OrderId)) return;

        var order = await _dbContext.Orders.FindAsync(eventData.OrderId);
        if (order == null) return;

        var pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.Header().Text("INVOICE").SemiBold().FontSize(36).FontColor(Colors.Blue.Darken2);
                page.Content().PaddingVertical(1, Unit.Centimetre).Column(x =>
                {
                    x.Item().Text($"Order ID: {order.Id}");
                    x.Item().Text($"Product ID: {order.ProductId}");
                    x.Item().Text($"Quantity: {order.Quantity}");
                    x.Item().Text($"Status: {order.Status}");
                });

                page.Footer().AlignCenter().Text("Thank you for your business!");
            });
        }).GeneratePdf();

        string fileName = $"invoice-{order.Id}.pdf";
        var containerClient = _blobServiceClient.GetBlobContainerClient("invoices");
        var blobClient = containerClient.GetBlobClient(fileName);

        using var stream = new MemoryStream(pdfBytes);
        await blobClient.UploadAsync(stream);

        order.Status = "Invoice_Generated";
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Successfully generated and uploaded PDF: {FileName}", fileName);


    }
}
