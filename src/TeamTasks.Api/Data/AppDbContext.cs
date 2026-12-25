using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Subtask> Subtasks => Set<Subtask>();
    public DbSet<StatusChange> StatusChanges => Set<StatusChange>();

    /// <summary>
    /// SQLite'ın yazma kilidini en baştan alır. Kuralın kontrolü ile kaydın yazılması arasına
    /// başka bir yazma isteği giremez; o istek sırasını bekler ve güncel veriyi görür.
    /// </summary>
    public Task<IDbContextTransaction> BeginWriteAsync(CancellationToken cancellationToken) =>
        Database.BeginTransactionAsync(cancellationToken);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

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

        modelBuilder.Entity<TaskItem>(task =>
        {
            task.Property(t => t.Title).HasMaxLength(200);
            task.Property(t => t.Description).HasMaxLength(2000);
            task.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
            task.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);

            task.HasOne(t => t.Assignee)
                .WithMany()
                .HasForeignKey(t => t.AssigneeId)
                .OnDelete(DeleteBehavior.Restrict);

            // İş yükü raporunun okuduğu bütün sütunlar indekste; rapor görev tablosuna hiç gitmez.
            task.HasIndex(t => new { t.AssigneeId, t.Status, t.DueDate, t.CompletedAt, t.StartedAt });

            // Görev silinince alt görevleri de silinir.
            task.HasMany(t => t.Subtasks)
                .WithOne()
                .HasForeignKey(s => s.TaskId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Subtask>().Property(s => s.Title).HasMaxLength(200);

        modelBuilder.Entity<StatusChange>(change =>
        {
            change.Property(c => c.FromStatus).HasConversion<string>().HasMaxLength(20);
            change.Property(c => c.ToStatus).HasConversion<string>().HasMaxLength(20);

            change.HasOne<TaskItem>()
                .WithMany()
                .HasForeignKey(c => c.TaskId)
                .OnDelete(DeleteBehavior.Cascade);

            change.HasOne(c => c.ChangedBy)
                .WithMany()
                .HasForeignKey(c => c.ChangedById)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
