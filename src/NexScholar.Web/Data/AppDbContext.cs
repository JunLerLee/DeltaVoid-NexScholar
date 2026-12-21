using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NexScholar.Web.Models;

namespace NexScholar.Web.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<WebhookAuditLog> WebhookAuditLogs => Set<WebhookAuditLog>();
    public DbSet<LearningMaterial> LearningMaterials => Set<LearningMaterial>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();
    public DbSet<Certificate> Certificates => Set<Certificate>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Event>().Property(e => e.Fee).HasPrecision(10, 2);
        b.Entity<Payment>().Property(p => p.Amount).HasPrecision(10, 2);
        b.Entity<Refund>().Property(r => r.Amount).HasPrecision(10, 2);

        // Prevent multiple cascade paths in SQL Server
        b.Entity<Event>()
            .HasOne(e => e.Organiser).WithMany().HasForeignKey(e => e.OrganiserId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Event>()
            .HasOne(e => e.Trainer).WithMany().HasForeignKey(e => e.TrainerId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Booking>()
            .HasOne(x => x.Participant).WithMany().HasForeignKey(x => x.ParticipantId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Refund>()
            .HasOne(r => r.Booking).WithMany(x => x.Refunds).HasForeignKey(r => r.BookingId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique safety locks
        b.Entity<Booking>().HasIndex(x => x.BookingReference).IsUnique();
        b.Entity<Booking>().HasIndex(x => x.QrToken).IsUnique();
        b.Entity<Booking>().HasIndex(x => new { x.EventId, x.ParticipantId })
            .HasFilter("[Status] IN (0, 1, 2)") // Held, Confirmed, Queued
            .IsUnique();

        b.Entity<Payment>().HasIndex(p => p.GatewayTransactionId).IsUnique();
        b.Entity<Attendance>().HasIndex(a => a.BookingId).IsUnique();
        b.Entity<Feedback>().HasIndex(f => f.BookingId).IsUnique();
        b.Entity<Certificate>().HasIndex(c => c.BookingId).IsUnique();
        b.Entity<Certificate>().HasIndex(c => c.VerificationCode).IsUnique();
    }
}