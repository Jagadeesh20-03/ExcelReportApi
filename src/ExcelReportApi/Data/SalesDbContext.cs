using ExcelReportApi.Models;
using Microsoft.EntityFrameworkCore;

namespace ExcelReportApi.Data;

public class SalesDbContext(DbContextOptions<SalesDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(product =>
        {
            product.Property(p => p.Name).HasMaxLength(100);
            product.Property(p => p.Category).HasMaxLength(50);
            product.Property(p => p.UnitPrice).HasPrecision(18, 2);
            product.HasIndex(p => p.Name).IsUnique();
        });

        modelBuilder.Entity<Order>(order =>
        {
            order.Property(o => o.CustomerName).HasMaxLength(150);
            order.Property(o => o.Region).HasConversion<string>().HasMaxLength(10);
            // Every report filters by date first, then optionally by region.
            order.HasIndex(o => new { o.OrderDate, o.Region });
        });

        modelBuilder.Entity<OrderLine>(line =>
        {
            line.Property(l => l.UnitPrice).HasPrecision(18, 2);
            line.HasOne(l => l.Product).WithMany().OnDelete(DeleteBehavior.Restrict);
            line.ToTable(t => t.HasCheckConstraint("CK_OrderLines_Quantity", "[Quantity] > 0"));
        });
    }
}
