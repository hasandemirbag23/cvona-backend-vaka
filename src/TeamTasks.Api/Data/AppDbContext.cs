using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Name).HasMaxLength(100);
            user.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);

            user.HasData(
                new User { Id = 1, Name = "Ayşe", Role = UserRole.Manager },
                new User { Id = 2, Name = "Mehmet", Role = UserRole.Member },
                new User { Id = 3, Name = "Zeynep", Role = UserRole.Member },
                new User { Id = 4, Name = "Can", Role = UserRole.Member });
        });
    }
}
