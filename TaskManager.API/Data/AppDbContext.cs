using Microsoft.EntityFrameworkCore;
using TaskManager.API.Models.Entities;

namespace TaskManager.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<TaskTag> TaskTags => Set<TaskTag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Composite PK for TaskTags
        modelBuilder.Entity<TaskTag>()
            .HasKey(tt => new { tt.TaskId, tt.TagId });

        // TaskItem relationships
        modelBuilder.Entity<TaskItem>()
            .HasOne(t => t.User)
            .WithMany(u => u.Tasks)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TaskItem>()
            .HasMany(t => t.TaskTags)
            .WithOne(tt => tt.Task)
            .HasForeignKey(tt => tt.TaskId);

        modelBuilder.Entity<Tag>()
            .HasMany(tg => tg.TaskTags)
            .WithOne(tt => tt.Tag)
            .HasForeignKey(tt => tt.TagId);

        // Unique email
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Unique tag name
        modelBuilder.Entity<Tag>()
            .HasIndex(tg => tg.Name)
            .IsUnique();

        // Global query filter — soft delete
        modelBuilder.Entity<TaskItem>()
            .HasQueryFilter(t => !t.IsDeleted);

        // Priority and Status stored as tinyint
        modelBuilder.Entity<TaskItem>()
            .Property(t => t.Priority)
            .HasConversion<byte>();

        modelBuilder.Entity<TaskItem>()
            .Property(t => t.Status)
            .HasConversion<byte>();

        // Seed tags
        modelBuilder.Entity<Tag>().HasData(
            new Tag { Id = 1,  Name = "Bug" },
            new Tag { Id = 2,  Name = "Feature" },
            new Tag { Id = 3,  Name = "Enhancement" },
            new Tag { Id = 4,  Name = "Documentation" },
            new Tag { Id = 5,  Name = "Research" },
            new Tag { Id = 6,  Name = "Testing" },
            new Tag { Id = 7,  Name = "Refactoring" },
            new Tag { Id = 8,  Name = "Infrastructure" },
            new Tag { Id = 9,  Name = "Security" },
            new Tag { Id = 10, Name = "Performance" }
        );
    }
}
