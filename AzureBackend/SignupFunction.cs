using AzureBackend.Domain;
using AzureBackend.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace AzureBackend.Function;


public class SignupFunction
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<SignupFunction> _logger;

    public SignupFunction(AppDbContext dbContext, ILogger<SignupFunction> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    [Function("Signup")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequest req)
    {
        var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
        var signupReq = JsonSerializer.Deserialize<AuthRequest>(requestBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (signupReq == null || string.IsNullOrEmpty(signupReq.Email) || string.IsNullOrEmpty(signupReq.Password))
        {
            return new BadRequestObjectResult("Email and Password are required.");
        }

        var existingUser = await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == signupReq.Email);
        if (existingUser != null)
        {
            return new ConflictObjectResult("A user with this email already exists.");
        }

        string hashedPassword = BCrypt.Net.BCrypt.HashPassword(signupReq.Password);

        var newUser = new User
        {
            Id = Guid.NewGuid().ToString(),
            Email = signupReq.Email,
            PasswordHash = hashedPassword,
            Role = string.IsNullOrEmpty(signupReq.Role) ? "Customer" : signupReq.Role
        };

        _dbContext.Users.Add(newUser);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("New user registered: {Email}", newUser.Email);

        return new OkObjectResult(new { Message = "User registered successfully." });
    }
}

public class AuthRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "Customer";
}