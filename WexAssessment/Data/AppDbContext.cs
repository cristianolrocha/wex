using Microsoft.EntityFrameworkCore;
using WexAssessment.Models;

namespace WexAssessment.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Purchase>(eb =>
        {
            eb.HasKey(e => e.Id);
            eb.Property(e => e.Description).HasMaxLength(50).IsRequired();
            eb.Property(e => e.AmountUsdCents).IsRequired();
        });

        modelBuilder.Entity<ExchangeRate>(eb =>
        {
            eb.HasKey(e => e.Id);
            eb.HasIndex(e => new { e.CurrencyCode, e.RateDate }).IsUnique();
        });
    }
}
