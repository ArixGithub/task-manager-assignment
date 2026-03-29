using TaskManager.API.Models.DTOs;

namespace TaskManager.API.Services;

public interface ITaskService
{
    Task<PagedResponse<TaskResponse>> GetTasksAsync(int page, int pageSize, int? tagId, int? priority, int? status);
    Task<TaskResponse?> GetTaskByIdAsync(int id);
    Task<TaskResponse> CreateTaskAsync(CreateTaskRequest request);
    Task<TaskResponse?> UpdateTaskAsync(int id, UpdateTaskRequest request);
    Task<bool> DeleteTaskAsync(int id);
    Task<List<MultiTaggedTaskResponse>> GetMultiTaggedTasksAsync();
    Task<List<TaskResponse>> GetBoardTasksAsync(int? tagId, int? priority, int? status);
}
