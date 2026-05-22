using AzureBackend.Domain;
using AzureBackend.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace AzureBackend.Function;

public class ManageProductsFunction
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<ManageProductsFunction> _logger;

    public ManageProductsFunction(AppDbContext dbContext, ILogger<ManageProductsFunction> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    [Function("AddProduct")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "Products")] HttpRequest req)
    {
        string authHeader = req.Headers["Authorization"].ToString();
        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
        {
            return new UnauthorizedResult();
        }

        string token = authHeader.Substring("Bearer ".Length).Trim();
        ClaimsPrincipal userClaims;

        try
        {
            var handler = new JwtSecurityTokenHandler();
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("SuperSecretKeyThatIsAtLeast32BytesLong!"));

            userClaims = handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = "ECommerceSandbox",
                ValidAudience = "ECommerceClients",
                IssuerSigningKey = key
            }, out _);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Invalid token: {Message}", ex.Message);
            return new UnauthorizedResult();
        }

        string role = userClaims.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        if (role != "Admin")
        {
            _logger.LogWarning("Access denied. User attempted to add a product without Admin rights.");
            return new StatusCodeResult(403);
        }

        var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
        var productDto = JsonSerializer.Deserialize<ProductDto>(requestBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (productDto == null || string.IsNullOrWhiteSpace(productDto.Name))
        {
            return new BadRequestObjectResult("Product name and valid pricing/stock required.");
        }

        var newProduct = new Product
        {
            Id = Guid.NewGuid().ToString(),
            Name = productDto.Name,
            StockQuantity = productDto.StockQuantity,
            Price = productDto.Price
        };

        _dbContext.Products.Add(newProduct);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Admin successfully added product: {ProductName}", newProduct.Name);

        return new OkObjectResult(newProduct);
    }
}

public class ProductDto
{
    public string Name { get; set; } = string.Empty;
    public int StockQuantity { get; set; }
    public decimal Price { get; set; }
}