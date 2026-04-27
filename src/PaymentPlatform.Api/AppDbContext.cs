using Microsoft.EntityFrameworkCore;
using PaymentPlatform.Api.Cards;
using PaymentPlatform.Api.Transactions;

namespace PaymentPlatform.Api;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Card>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).IsRequired().HasMaxLength(200);
            e.Property(c => c.CreditLimit).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<Transaction>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.AmountUsd).HasColumnType("decimal(18,2)");
            e.Property(t => t.TransactionDate).HasConversion(
                d => d.ToString("yyyy-MM-dd"),
                s => DateOnly.Parse(s));
        });
    }
}