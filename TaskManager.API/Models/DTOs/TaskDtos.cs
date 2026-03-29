using TaskManager.API.Models.Entities;
using TaskStatus = TaskManager.API.Models.Entities.TaskStatus;

namespace TaskManager.API.Models.DTOs;

// Shared base — Create and Update have the same fields
public abstract class TaskRequestBase
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public TaskStatus Status { get; set; } = TaskStatus.Pending;
    public int UserId { get; set; }
    public List<int> TagIds { get; set; } = new();
}

public class CreateTaskRequest : TaskRequestBase { }
public class UpdateTaskRequest : TaskRequestBase { }

public class TaskResponse
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public TaskPriority Priority { get; set; }
    public TaskStatus Status { get; set; }
    public int UserId { get; set; }
    public UserResponse? User { get; set; }
    public List<TagResponse> Tags { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class PagedResponse<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class MultiTaggedTaskResponse
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public TaskPriority Priority { get; set; }
    public TaskStatus Status { get; set; }
    public int TagCount { get; set; }
    public string Tags { get; set; } = string.Empty;
}
