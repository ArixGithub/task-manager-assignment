using System.ComponentModel.DataAnnotations;

namespace TaskManager.API.Models.Entities;

public class Tag
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public ICollection<TaskTag> TaskTags { get; set; } = new List<TaskTag>();
}
