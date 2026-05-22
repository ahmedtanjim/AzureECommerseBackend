using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace AzureBackend.Function;

public class NotificationFunctions
{
    private readonly ILogger<NotificationFunctions> _logger;

    public NotificationFunctions(ILogger<NotificationFunctions> logger)
    {
        _logger = logger;
    }

    [Function("negotiate")]
    public string Negotiate([HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req,
        [SignalRConnectionInfoInput(HubName = "shopHub")] string connectionInfo)
    {
        _logger.LogInformation("Negotiate function called to get SignalR connection info.");
        return connectionInfo;
    }

    [Function("BroadcastInvoice")]
    [SignalROutput(HubName = "shopHub", ConnectionStringSetting = "AzureSignalRConnectionString")]
    public SignalRMessageAction Run(
        [BlobTrigger("invoices/{name}", Connection = "AzureWebJobsStorage")] Stream stream, string name)
    {
        _logger.LogInformation("Blob trigger fired for file: {FileName}. Broadcasting to frontend...", name);
        return new SignalRMessageAction("invoiceReady", new object[]
        {
            new
            {
                FileName = name,
                Message = "A new invoice is ready for download!"
            }
        });
    }
}
