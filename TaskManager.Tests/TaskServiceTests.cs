using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TaskManager.API.Data;
using TaskManager.API.Models.DTOs;
using TaskManager.API.Models.Entities;
using TaskManager.API.Services;
using TaskStatus = TaskManager.API.Models.Entities.TaskStatus;

namespace TaskManager.Tests;

public class TaskServiceTests
{
    private AppDbContext CreateContext(string name)
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        var ctx = new AppDbContext(opts);
        ctx.Database.EnsureCreated();
        return ctx;
    }

    private static User SeedUser(AppDbContext db)
    {
        var user = new User { FullName = "Test User", Telephone = "0501234567", Email = "test@example.com", CreatedAt = DateTime.UtcNow };
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }

    [Fact]
    public async System.Threading.Tasks.Task CreateTask_HappyPath_ReturnsTask()
    {
        using var db = CreateContext(nameof(CreateTask_HappyPath_ReturnsTask));
        var user = SeedUser(db);
        var service = new TaskService(db);

        var request = new CreateTaskRequest
        {
            Title = "Test Task",
            Description = "Description",
            DueDate = DateTime.UtcNow.AddDays(3),
            Priority = TaskPriority.High,
            Status = TaskStatus.Pending,
            UserId = user.Id,
            TagIds = new List<int>()
        };

        var result = await service.CreateTaskAsync(request);

        result.Should().NotBeNull();
        result.Title.Should().Be("Test Task");
        result.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async System.Threading.Tasks.Task CreateTask_PastDueDate_IsAllowedByService()
    {
        // Validation of past DueDate is done by FluentValidation in the API pipeline,
        // not in the service layer. The service itself accepts any date.
        using var db = CreateContext(nameof(CreateTask_PastDueDate_IsAllowedByService));
        var user = SeedUser(db);
        var service = new TaskService(db);

        var request = new CreateTaskRequest
        {
            Title = "Past Task",
            Description = "Desc",
            DueDate = DateTime.UtcNow.AddDays(-1),
            UserId = user.Id,
            TagIds = new List<int>()
        };

        var result = await service.CreateTaskAsync(request);
        result.Should().NotBeNull();
        result.DueDate.Should().BeBefore(DateTime.UtcNow);
    }

    [Fact]
    public async System.Threading.Tasks.Task SoftDelete_SetIsDeletedTrue()
    {
        using var db = CreateContext(nameof(SoftDelete_SetIsDeletedTrue));
        var user = SeedUser(db);
        var service = new TaskService(db);

        var task = await service.CreateTaskAsync(new CreateTaskRequest
        {
            Title = "ToDelete",
            Description = "Desc",
            DueDate = DateTime.UtcNow.AddDays(1),
            UserId = user.Id,
            TagIds = new List<int>()
        });

        var deleted = await service.DeleteTaskAsync(task.Id);
        deleted.Should().BeTrue();

        // After soft delete, should not be found (global query filter)
        var found = await service.GetTaskByIdAsync(task.Id);
        found.Should().BeNull();
    }

    [Fact]
    public async System.Threading.Tasks.Task Pagination_ReturnsCorrectPage()
    {
        using var db = CreateContext(nameof(Pagination_ReturnsCorrectPage));
        var user = SeedUser(db);
        var service = new TaskService(db);

        for (int i = 1; i <= 15; i++)
        {
            await service.CreateTaskAsync(new CreateTaskRequest
            {
                Title = $"Task {i}",
                Description = "Desc",
                DueDate = DateTime.UtcNow.AddDays(i),
                UserId = user.Id,
                TagIds = new List<int>()
            });
        }

        var page1 = await service.GetTasksAsync(1, 10, null, null, null);
        var page2 = await service.GetTasksAsync(2, 10, null, null, null);

        page1.Items.Should().HaveCount(10);
        page1.TotalCount.Should().Be(15);
        page2.Items.Should().HaveCount(5);
    }

    [Fact]
    public async System.Threading.Tasks.Task UpdateTask_FutureDueDate_ResetsNotifiedAt()
    {
        using var db = CreateContext(nameof(UpdateTask_FutureDueDate_ResetsNotifiedAt));
        var user = SeedUser(db);
        var service = new TaskService(db);

        // Create a task that was already notified (overdue)
        var task = await service.CreateTaskAsync(new CreateTaskRequest
        {
            Title = "Was Overdue",
            Description = "Desc",
            DueDate = DateTime.UtcNow.AddDays(-1),
            UserId = user.Id,
            TagIds = new List<int>()
        });

        // Manually set NotifiedAt to simulate worker having processed it
        var entity = await db.Tasks.IgnoreQueryFilters().FirstAsync(t => t.Id == task.Id);
        entity.NotifiedAt = DateTime.UtcNow.AddMinutes(-5);
        await db.SaveChangesAsync();

        // Update with a future due date — NotifiedAt should be cleared
        await service.UpdateTaskAsync(task.Id, new UpdateTaskRequest
        {
            Title = task.Title,
            Description = task.Description,
            DueDate = DateTime.UtcNow.AddDays(3),
            Priority = task.Priority,
            Status = task.Status,
            UserId = task.UserId,
            TagIds = new List<int>()
        });

        var updated = await db.Tasks.IgnoreQueryFilters().FirstAsync(t => t.Id == task.Id);
        updated.NotifiedAt.Should().BeNull();
    }

    [Fact]
    public async System.Threading.Tasks.Task GetTaskById_NonExistentId_ReturnsNull()
    {
        using var db = CreateContext(nameof(GetTaskById_NonExistentId_ReturnsNull));
        var service = new TaskService(db);

        var result = await service.GetTaskByIdAsync(9999);

        result.Should().BeNull();
    }

    [Fact]
    public async System.Threading.Tasks.Task DeleteTask_NonExistentId_ReturnsFalse()
    {
        using var db = CreateContext(nameof(DeleteTask_NonExistentId_ReturnsFalse));
        var service = new TaskService(db);

        var result = await service.DeleteTaskAsync(9999);

        result.Should().BeFalse();
    }

    [Fact]
    public async System.Threading.Tasks.Task CreateTask_InvalidUserId_ThrowsArgumentException()
    {
        using var db = CreateContext(nameof(CreateTask_InvalidUserId_ThrowsArgumentException));
        var service = new TaskService(db);

        var act = () => service.CreateTaskAsync(new CreateTaskRequest
        {
            Title = "Task",
            Description = "Desc",
            DueDate = DateTime.UtcNow.AddDays(1),
            UserId = 9999,
            TagIds = new List<int>()
        });

        await act.Should().ThrowAsync<ArgumentException>().WithMessage("*9999*");
    }

    [Fact]
    public async System.Threading.Tasks.Task UpdateTask_NonExistentId_ReturnsNull()
    {
        using var db = CreateContext(nameof(UpdateTask_NonExistentId_ReturnsNull));
        var user = SeedUser(db);
        var service = new TaskService(db);

        var result = await service.UpdateTaskAsync(9999, new UpdateTaskRequest
        {
            Title = "X",
            Description = "X",
            DueDate = DateTime.UtcNow.AddDays(1),
            UserId = user.Id,
            TagIds = new List<int>()
        });

        result.Should().BeNull();
    }

    [Fact]
    public async System.Threading.Tasks.Task UpdateTask_PastDueDate_DoesNotResetNotifiedAt()
    {
        using var db = CreateContext(nameof(UpdateTask_PastDueDate_DoesNotResetNotifiedAt));
        var user = SeedUser(db);
        var service = new TaskService(db);

        var task = await service.CreateTaskAsync(new CreateTaskRequest
        {
            Title = "Overdue",
            Description = "Desc",
            DueDate = DateTime.UtcNow.AddDays(-1),
            UserId = user.Id,
            TagIds = new List<int>()
        });

        // Simulate worker already notified
        var entity = await db.Tasks.IgnoreQueryFilters().FirstAsync(t => t.Id == task.Id);
        var notifiedTime = DateTime.UtcNow.AddMinutes(-5);
        entity.NotifiedAt = notifiedTime;
        await db.SaveChangesAsync();

        // Update with another past due date — NotifiedAt should stay set
        await service.UpdateTaskAsync(task.Id, new UpdateTaskRequest
        {
            Title = task.Title,
            Description = task.Description,
            DueDate = DateTime.UtcNow.AddDays(-2),
            Priority = task.Priority,
            Status = task.Status,
            UserId = task.UserId,
            TagIds = new List<int>()
        });

        var updated = await db.Tasks.IgnoreQueryFilters().FirstAsync(t => t.Id == task.Id);
        updated.NotifiedAt.Should().NotBeNull();
    }

    [Fact]
    public async System.Threading.Tasks.Task NotifiedAt_Dedup_OnlyFirstUpdateApplies()
    {
        using var db = CreateContext(nameof(NotifiedAt_Dedup_OnlyFirstUpdateApplies));
        var user = SeedUser(db);

        var task = new TaskItem
        {
            Title = "Overdue",
            Description = "Desc",
            DueDate = DateTime.UtcNow.AddDays(-1),
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Tasks.Add(task);
        await db.SaveChangesAsync();

        // First update — NotifiedAt is null, so we apply it
        var candidate = await db.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == task.Id && t.NotifiedAt == null);
        candidate.Should().NotBeNull();
        candidate!.NotifiedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        // Second attempt — NotifiedAt is already set, should find nothing
        var candidate2 = await db.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == task.Id && t.NotifiedAt == null);
        candidate2.Should().BeNull();
    }
}
