using TaskManager.API.Models.DTOs;

namespace TaskManager.API.Services;

public interface ITagService
{
    Task<List<TagResponse>> GetTagsAsync();
}
