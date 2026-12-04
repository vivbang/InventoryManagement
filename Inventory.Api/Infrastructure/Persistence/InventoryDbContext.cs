using Inventory.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Infrastructure.Persistence;

public sealed class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options)
    {       
    }

    public DbSet<Product> Products => Set<Product>();
 
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        //make id primary key
        modelBuilder.Entity<Product>(e => {
            e.HasKey(p=>p.Id);

            e.Property(p => p.Name)
             .IsRequired()
             .HasMaxLength(200);

             e.Property(p => p.Price)
              .HasPrecision(18,2);

            e.Property(p => p.TotalStock);
            
            e.Property(p => p.ReservedStock);

            e.Property(p => p.Version)
             .IsConcurrencyToken();

            // Calculated property; not stored in the database
            e.Ignore(p => p.AvailableStock);
        });



    }

}