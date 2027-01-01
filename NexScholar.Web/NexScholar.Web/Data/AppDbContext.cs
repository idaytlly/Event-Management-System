using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NexScholar.Web.Models;

namespace NexScholar.Web.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<EventSession> EventSessions => Set<EventSession>();
    public DbSet<EventStatusHistory> EventStatusHistories => Set<EventStatusHistory>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Event>()
            .HasOne(e => e.Organiser)
            .WithMany()
            .HasForeignKey(e => e.OrganiserID)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Event>()
            .HasOne(e => e.Trainer)
            .WithMany()
            .HasForeignKey(e => e.TrainerID)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<EventSession>()
            .HasOne(s => s.Event)
            .WithMany(e => e.Sessions)
            .HasForeignKey(s => s.EventID)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<EventSession>()
            .HasIndex(s => new { s.EventID, s.StartsAt });

        b.Entity<EventStatusHistory>()
            .HasOne(h => h.Event)
            .WithMany(e => e.StatusHistories)
            .HasForeignKey(h => h.EventID)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<EventStatusHistory>()
            .HasOne(h => h.ChangedBy)
            .WithMany()
            .HasForeignKey(h => h.ChangedByID)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<EventStatusHistory>()
            .HasIndex(h => new { h.EventID, h.ChangedAt });
    }
}