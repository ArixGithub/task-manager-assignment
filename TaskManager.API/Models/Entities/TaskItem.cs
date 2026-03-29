using System.ComponentModel.DataAnnotations;

namespace TaskManager.API.Models.Entities;

public enum TaskPriority : byte
{
    Low = 0,
    Medium = 1,
    High = 2
}

public enum TaskStatus : byte
{
    Pending = 0,
    InProgress = 1,
    Done = 2,
    Cancelled = 3
}

public class TaskItem
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public DateTime DueDate { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public TaskStatus Status { get; set; } = TaskStatus.Pending;

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    public DateTime? NotifiedAt { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<TaskTag> TaskTags { get; set; } = new List<TaskTag>();
}
