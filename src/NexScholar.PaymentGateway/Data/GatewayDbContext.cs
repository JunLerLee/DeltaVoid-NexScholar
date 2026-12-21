using Microsoft.EntityFrameworkCore;
using NexScholar.PaymentGateway.Models;

namespace NexScholar.PaymentGateway.Data;

public class GatewayDbContext : DbContext
{
    public GatewayDbContext(DbContextOptions<GatewayDbContext> options) : base(options) { }

    public DbSet<CheckoutSession> CheckoutSessions => Set<CheckoutSession>();
    public DbSet<GatewayTransaction> GatewayTransactions => Set<GatewayTransaction>();
    public DbSet<GatewayRefund> GatewayRefunds => Set<GatewayRefund>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<CheckoutSession>().Property(x => x.Amount).HasPrecision(10, 2);
        b.Entity<GatewayTransaction>().Property(x => x.Amount).HasPrecision(10, 2);
        b.Entity<GatewayRefund>().Property(x => x.Amount).HasPrecision(10, 2);
        b.Entity<CheckoutSession>().HasIndex(x => x.SessionToken).IsUnique();
        b.Entity<GatewayTransaction>().HasIndex(x => x.TransactionRef).IsUnique();
        b.Entity<GatewayRefund>().HasIndex(x => x.RefundRef).IsUnique();
    }
}