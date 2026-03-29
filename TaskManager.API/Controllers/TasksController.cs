using Microsoft.AspNetCore.Mvc;
using TaskManager.API.Models.DTOs;
using TaskManager.API.Services;

namespace TaskManager.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService) => _taskService = taskService;

    [HttpGet]
    public async Task<ActionResult<PagedResponse<TaskResponse>>> GetTasks(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] int? tagId = null,
        [FromQuery] int? priority = null,
        [FromQuery] int? status = null)
    {
        var result = await _taskService.GetTasksAsync(page, pageSize, tagId, priority, status);
        return Ok(result);
    }

    [HttpGet("board")]
    public async Task<ActionResult<List<TaskResponse>>> GetBoardTasks(
        [FromQuery] int? tagId = null,
        [FromQuery] int? priority = null,
        [FromQuery] int? status = null)
    {
        return Ok(await _taskService.GetBoardTasksAsync(tagId, priority, status));
    }

    [HttpGet("multi-tagged")]
    public async Task<ActionResult<List<MultiTaggedTaskResponse>>> GetMultiTagged()
    {
        return Ok(await _taskService.GetMultiTaggedTasksAsync());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TaskResponse>> GetTask(int id)
    {
        var task = await _taskService.GetTaskByIdAsync(id);
        return task == null ? NotFound() : Ok(task);
    }

    [HttpPost]
    public async Task<ActionResult<TaskResponse>> CreateTask([FromBody] CreateTaskRequest request)
    {
        try
        {
            var task = await _taskService.CreateTaskAsync(request);
            return CreatedAtAction(nameof(GetTask), new { id = task.Id }, task);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<TaskResponse>> UpdateTask(int id, [FromBody] UpdateTaskRequest request)
    {
        try
        {
            var task = await _taskService.UpdateTaskAsync(id, request);
            return task == null ? NotFound() : Ok(task);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTask(int id)
    {
        var deleted = await _taskService.DeleteTaskAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
