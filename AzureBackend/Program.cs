using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using AzureBackend.Application.Commands.PlaceOrder;
using AzureBackend.Application.Interfaces;
using AzureBackend.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices((context, services) =>
    {
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = "ECommerceSandbox",
                ValidAudience = "ECommerceClients",
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("SuperSecretKeyThatIsAtLeast32BytesLong!")),
            };
        });

        services.AddAuthorization();

        string sqlConnection = context.Configuration["SqlConnectionString"];
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(sqlConnection));

        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(PlaceOrderCommand).Assembly));

        services.AddSingleton(x =>
        {
            var queueClient = new QueueClient("UseDevelopmentStorage=true", "orders-to-process");
            queueClient.CreateIfNotExists();
            return queueClient;
        });

        services.AddKeyedSingleton("PdfQueue", (sp, key) =>
        {
            var queueClient = new QueueClient("UseDevelopmentStorage=true", "pdf-generation");
            queueClient.CreateIfNotExists();
            return queueClient;
        });

        services.AddSingleton(x =>
        {
            var blobServiceClient = new BlobServiceClient("UseDevelopmentStorage=true");
            var containerClient = blobServiceClient.GetBlobContainerClient("invoices");
            containerClient.CreateIfNotExists();
            return blobServiceClient;

        });
    })
    .Build();



host.Run();