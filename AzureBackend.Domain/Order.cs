namespace AzureBackend.Domain;

public class Order
{
    public string Id { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Status { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;
    public User? User { get; set; }
    public string ProductId { get; set; } = string.Empty;
    public Product? Product { get; set; }
}
