using AzureBackend.Application.Interfaces;
using AzureBackend.Domain;
using Microsoft.EntityFrameworkCore;
namespace AzureBackend.Infrastructure.Data;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<Order> Orders { get; set; }
}







