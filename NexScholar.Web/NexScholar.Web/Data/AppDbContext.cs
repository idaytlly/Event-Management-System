using Microsoft.EntityFrameworkCore;
using NexScholar.Web.Models;
using System.Reflection.Emit;

namespace NexScholar.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();

        b.Entity<Role>().HasData(
            new Role { RoleID = 1, RoleName = "Administrator" },
            new Role { RoleID = 2, RoleName = "Organiser" },
            new Role { RoleID = 3, RoleName = "Trainer" },
            new Role { RoleID = 4, RoleName = "Participant" });
    }
}