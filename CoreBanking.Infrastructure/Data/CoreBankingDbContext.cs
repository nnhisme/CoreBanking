using CoreBanking.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;

namespace CoreBanking.Infrastructure.Data;

public class CoreBankingDbContext : DbContext
{
    public CoreBankingDbContext()
    {
    }
    public CoreBankingDbContext(DbContextOptions<CoreBankingDbContext> options) : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired();
            entity.Property(e => e.Address).IsRequired();
            entity.HasMany(e => e.Accounts)
                  .WithOne(a => a.Customer)
                  .HasForeignKey(a => a.CustomerId);
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AccountNumber).IsRequired();
            entity.Property(e => e.Balance).IsRequired();
            entity.HasMany(e => e.Transactions)
                  .WithOne(t => t.Account)
                  .HasForeignKey(t => t.AccountId);
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Amount).IsRequired();
            entity.Property(e => e.DateUtc).IsRequired();
            entity.Property(e => e.Description).IsRequired();
            entity.Property(e => e.Type).IsRequired();
        });
    }
}