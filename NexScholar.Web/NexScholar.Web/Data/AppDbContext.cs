using Microsoft.EntityFrameworkCore;
using NexScholar.Web.Models;

namespace NexScholar.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Event> Events => Set<Event>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<User>().HasIndex(u => u.Email).IsUnique();

        b.Entity<Role>().HasData(
            new Role { RoleID = 1, RoleName = "Administrator" },
            new Role { RoleID = 2, RoleName = "Organiser" },
            new Role { RoleID = 3, RoleName = "Trainer" },
            new Role { RoleID = 4, RoleName = "Participant" });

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
    }
}