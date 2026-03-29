using Microsoft.EntityFrameworkCore;
using TaskManager.API.Data;
using TaskManager.API.Models.DTOs;
using TaskManager.API.Models.Entities;

namespace TaskManager.API.Services;

public class TaskService : ITaskService
{
    private readonly AppDbContext _db;

    public TaskService(AppDbContext db) => _db = db;

    public async Task<PagedResponse<TaskResponse>> GetTasksAsync(int page, int pageSize, int? tagId, int? priority, int? status)
    {
        var query = BuildFilteredQuery(tagId, priority, status);
        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResponse<TaskResponse>
        {
            Items = items.Select(MapToResponse).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<List<TaskResponse>> GetBoardTasksAsync(int? tagId, int? priority, int? status)
    {
        var items = await BuildFilteredQuery(tagId, priority, status)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
        return items.Select(MapToResponse).ToList();
    }

    public async Task<TaskResponse?> GetTaskByIdAsync(int id)
    {
        var task = await _db.Tasks
            .Include(t => t.User)
            .Include(t => t.TaskTags).ThenInclude(tt => tt.Tag)
            .FirstOrDefaultAsync(t => t.Id == id);
        return task == null ? null : MapToResponse(task);
    }

    public async Task<TaskResponse> CreateTaskAsync(CreateTaskRequest request)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == request.UserId))
            throw new ArgumentException($"User {request.UserId} not found.");

        var tags = await _db.Tags.Where(tg => request.TagIds.Contains(tg.Id)).ToListAsync();
        if (tags.Count != request.TagIds.Distinct().Count())
            throw new ArgumentException("One or more tag IDs are invalid.");

        var task = new TaskItem
        {
            Title = request.Title,
            Description = request.Description,
            DueDate = request.DueDate,
            Priority = request.Priority,
            Status = request.Status,
            UserId = request.UserId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            TaskTags = tags.Select(tg => new TaskTag { TagId = tg.Id }).ToList()
        };

        _db.Tasks.Add(task);
        await _db.SaveChangesAsync();
        return await GetTaskByIdAsync(task.Id) ?? MapToResponse(task);
    }

    public async Task<TaskResponse?> UpdateTaskAsync(int id, UpdateTaskRequest request)
    {
        var task = await _db.Tasks
            .Include(t => t.TaskTags)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (task == null) return null;

        task.Title = request.Title;
        task.Description = request.Description;
        task.Priority = request.Priority;
        task.Status = request.Status;
        task.UserId = request.UserId;
        task.UpdatedAt = DateTime.UtcNow;

        // Reset NotifiedAt if due date is pushed to the future so the worker re-notifies when it lapses again
        if (request.DueDate > DateTime.UtcNow)
            task.NotifiedAt = null;
        task.DueDate = request.DueDate;

        _db.TaskTags.RemoveRange(task.TaskTags);
        task.TaskTags = request.TagIds.Select(tid => new TaskTag { TaskId = task.Id, TagId = tid }).ToList();

        await _db.SaveChangesAsync();
        return await GetTaskByIdAsync(id);
    }

    public async Task<bool> DeleteTaskAsync(int id)
    {
        var task = await _db.Tasks.FirstOrDefaultAsync(t => t.Id == id);
        if (task == null) return false;

        task.IsDeleted = true;
        task.DeletedAt = DateTime.UtcNow;
        task.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<MultiTaggedTaskResponse>> GetMultiTaggedTasksAsync() =>
        await _db.Tasks
            .Include(t => t.TaskTags).ThenInclude(tt => tt.Tag)
            .Where(t => t.TaskTags.Count >= 2)
            .Select(t => new MultiTaggedTaskResponse
            {
                Id = t.Id,
                Title = t.Title,
                DueDate = t.DueDate,
                Priority = t.Priority,
                Status = t.Status,
                TagCount = t.TaskTags.Count,
                Tags = string.Join(", ", t.TaskTags.Select(tt => tt.Tag.Name).OrderBy(n => n))
            })
            .OrderByDescending(r => r.TagCount)
            .ToListAsync();

    // Shared filter query used by both paginated and board endpoints
    private IQueryable<TaskItem> BuildFilteredQuery(int? tagId, int? priority, int? status)
    {
        var query = _db.Tasks
            .Include(t => t.User)
            .Include(t => t.TaskTags).ThenInclude(tt => tt.Tag)
            .AsQueryable();

        if (tagId.HasValue)
            query = query.Where(t => t.TaskTags.Any(tt => tt.TagId == tagId.Value));
        if (priority.HasValue)
            query = query.Where(t => (byte)t.Priority == priority.Value);
        if (status.HasValue)
            query = query.Where(t => (byte)t.Status == status.Value);

        return query;
    }

    private static TaskResponse MapToResponse(TaskItem task) => new()
    {
        Id = task.Id,
        Title = task.Title,
        Description = task.Description,
        DueDate = task.DueDate,
        Priority = task.Priority,
        Status = task.Status,
        UserId = task.UserId,
        User = task.User == null ? null : new UserResponse
        {
            Id = task.User.Id,
            FullName = task.User.FullName,
            Telephone = task.User.Telephone,
            Email = task.User.Email,
            CreatedAt = task.User.CreatedAt
        },
        Tags = task.TaskTags?.Select(tt => new TagResponse { Id = tt.TagId, Name = tt.Tag?.Name ?? "" }).ToList() ?? new(),
        CreatedAt = task.CreatedAt,
        UpdatedAt = task.UpdatedAt
    };
}
