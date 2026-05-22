using AzureBackend.Domain;
using Microsoft.EntityFrameworkCore;

namespace AzureBackend.Application.Interfaces;

public interface IAppDbContext
{
    DbSet<User> Users { get; set; }
    DbSet<Product> Products { get; set; }
    DbSet<Order> Orders { get; set; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
