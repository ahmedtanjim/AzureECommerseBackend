using AzureBackend.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace AzureBackend.Function;

public class LoginFunction
{
    private readonly AppDbContext _dbContext;

    public LoginFunction(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [Function("Login")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequest req)
    {
        var requestBody = await new StreamReader(req.Body).ReadToEndAsync();
        var loginReq = JsonSerializer.Deserialize<AuthRequest>(requestBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (loginReq == null || string.IsNullOrEmpty(loginReq.Email) || string.IsNullOrEmpty(loginReq.Password))
        {
            return new BadRequestObjectResult("Email required.");
        }

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == loginReq.Email);
        if (user == null)
        {
            return new UnauthorizedObjectResult("Invalid email or password.");
        }

        bool isPasswordValid = BCrypt.Net.BCrypt.Verify(loginReq.Password, user.PasswordHash);
        if (!isPasswordValid)
        {
            return new UnauthorizedObjectResult("Invalid email or password.");
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("SuperSecretKeyThatIsAtLeast32BytesLong!"));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: "ECommerceSandbox",
            audience: "ECommerceClients",
            claims: claims,
            expires: DateTime.Now.AddHours(2),
            signingCredentials: creds
        );

        return new OkObjectResult(new { Token = new JwtSecurityTokenHandler().WriteToken(token) });
    }

}


