namespace AzureBackend.Domain;

public class User
{
    public string Id { get; set; }
    public string Email { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; }
    public ICollection<Order> Orders { get; set; }
}
