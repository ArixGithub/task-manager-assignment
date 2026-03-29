using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using TaskManager.API.Data;
using TaskManager.API.Models.DTOs;
using TaskManager.API.Models.Entities;
using TaskStatus = TaskManager.API.Models.Entities.TaskStatus;

namespace TaskManager.Tests;

public class IntegrationTests : IDisposable
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public IntegrationTests()
    {
        _factory = new CustomWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async System.Threading.Tasks.Task CreateUser_Then_CreateTask_ReadBack()
    {
        // Create user
        var userResp = await _client.PostAsJsonAsync("/api/users", new UserRequest
        {
            FullName = "Integration User",
            Telephone = "+1234567890",
            Email = "integration@test.com"
        });
        userResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var user = await userResp.Content.ReadFromJsonAsync<UserResponse>();
        user.Should().NotBeNull();

        // Create task
        var taskResp = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest
        {
            Title = "Integration Task",
            Description = "Test description for integration",
            DueDate = DateTime.UtcNow.AddDays(5),
            Priority = TaskPriority.Medium,
            Status = TaskStatus.Pending,
            UserId = user!.Id,
            TagIds = new List<int>()
        });
        taskResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var task = await taskResp.Content.ReadFromJsonAsync<TaskResponse>();
        task.Should().NotBeNull();
        task!.Title.Should().Be("Integration Task");

        // Read back
        var getResp = await _client.GetAsync($"/api/tasks/{task.Id}");
        getResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await getResp.Content.ReadFromJsonAsync<TaskResponse>();
        fetched!.Id.Should().Be(task.Id);
    }

    [Fact]
    public async System.Threading.Tasks.Task UpdateTask_ThenSoftDelete_NotInList()
    {
        // Setup user
        var userResp = await _client.PostAsJsonAsync("/api/users", new UserRequest
        {
            FullName = "Delete User",
            Telephone = "0501111111",
            Email = "delete@test.com"
        });
        var user = await userResp.Content.ReadFromJsonAsync<UserResponse>();

        // Create
        var createResp = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest
        {
            Title = "To Update",
            Description = "Before update",
            DueDate = DateTime.UtcNow.AddDays(2),
            UserId = user!.Id,
            TagIds = new List<int>()
        });
        var task = await createResp.Content.ReadFromJsonAsync<TaskResponse>();

        // Update
        var updateResp = await _client.PutAsJsonAsync($"/api/tasks/{task!.Id}", new UpdateTaskRequest
        {
            Title = "Updated Title",
            Description = "After update",
            DueDate = DateTime.UtcNow.AddDays(3),
            Priority = TaskPriority.High,
            Status = TaskStatus.InProgress,
            UserId = user.Id,
            TagIds = new List<int>()
        });
        updateResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updateResp.Content.ReadFromJsonAsync<TaskResponse>();
        updated!.Title.Should().Be("Updated Title");
        updated.Status.Should().Be(TaskStatus.InProgress);

        // Soft delete
        var deleteResp = await _client.DeleteAsync($"/api/tasks/{task.Id}");
        deleteResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Not in list
        var listResp = await _client.GetAsync("/api/tasks?page=1&pageSize=100");
        var list = await listResp.Content.ReadFromJsonAsync<PagedResponse<TaskResponse>>();
        list!.Items.Should().NotContain(t => t.Id == task.Id);
    }

    [Fact]
    public async System.Threading.Tasks.Task GetMultiTagged_ReturnsCorrectShape()
    {
        var resp = await _client.GetAsync("/api/tasks/multi-tagged");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await resp.Content.ReadFromJsonAsync<List<MultiTaggedTaskResponse>>();
        result.Should().NotBeNull();
    }

    [Fact]
    public async System.Threading.Tasks.Task GetBoardTasks_ReturnsAllTasks()
    {
        // Create user
        var userResp = await _client.PostAsJsonAsync("/api/users", new UserRequest
        {
            FullName = "Board User",
            Telephone = "0503333333",
            Email = "board@test.com"
        });
        var user = await userResp.Content.ReadFromJsonAsync<UserResponse>();

        // Create two tasks
        foreach (var title in new[] { "Board Task 1", "Board Task 2" })
        {
            await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest
            {
                Title = title,
                Description = "Desc",
                DueDate = DateTime.UtcNow.AddDays(1),
                UserId = user!.Id,
                TagIds = new List<int>()
            });
        }

        var resp = await _client.GetAsync("/api/tasks/board");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await resp.Content.ReadFromJsonAsync<List<TaskResponse>>();
        result.Should().NotBeNull();
        result!.Should().Contain(t => t.Title == "Board Task 1");
        result.Should().Contain(t => t.Title == "Board Task 2");
    }

    [Fact]
    public async System.Threading.Tasks.Task CreateTask_PastDueDate_Returns400()
    {
        var userResp = await _client.PostAsJsonAsync("/api/users", new UserRequest
        {
            FullName = "Past User",
            Telephone = "0502222222",
            Email = "past@test.com"
        });
        var user = await userResp.Content.ReadFromJsonAsync<UserResponse>();

        var resp = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest
        {
            Title = "Past Task",
            Description = "Desc",
            DueDate = DateTime.UtcNow.AddDays(-1),
            UserId = user!.Id,
            TagIds = new List<int>()
        });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async System.Threading.Tasks.Task CreateTask_MissingTitle_Returns400()
    {
        var userResp = await _client.PostAsJsonAsync("/api/users", new UserRequest
        {
            FullName = "Title User",
            Telephone = "0501111111",
            Email = "title@test.com"
        });
        var user = await userResp.Content.ReadFromJsonAsync<UserResponse>();

        var resp = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest
        {
            Title = "",
            Description = "Desc",
            DueDate = DateTime.UtcNow.AddDays(1),
            UserId = user!.Id,
            TagIds = new List<int>()
        });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async System.Threading.Tasks.Task CreateTask_NonExistentUser_Returns400()
    {
        var resp = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest
        {
            Title = "Ghost Task",
            Description = "Desc",
            DueDate = DateTime.UtcNow.AddDays(1),
            UserId = 99999,
            TagIds = new List<int>()
        });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async System.Threading.Tasks.Task GetTask_NonExistentId_Returns404()
    {
        var resp = await _client.GetAsync("/api/tasks/99999");
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async System.Threading.Tasks.Task DeleteTask_NonExistentId_Returns404()
    {
        var resp = await _client.DeleteAsync("/api/tasks/99999");
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async System.Threading.Tasks.Task UpdateTask_NonExistentId_Returns404()
    {
        var resp = await _client.PutAsJsonAsync("/api/tasks/99999", new UpdateTaskRequest
        {
            Title = "X",
            Description = "X",
            DueDate = DateTime.UtcNow.AddDays(1),
            UserId = 1,
            TagIds = new List<int>()
        });
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async System.Threading.Tasks.Task CreateUser_InvalidEmail_Returns400()
    {
        var resp = await _client.PostAsJsonAsync("/api/users", new UserRequest
        {
            FullName = "Bad Email",
            Telephone = "0501234567",
            Email = "not-an-email"
        });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async System.Threading.Tasks.Task CreateUser_InvalidTelephone_Returns400()
    {
        var resp = await _client.PostAsJsonAsync("/api/users", new UserRequest
        {
            FullName = "Bad Phone",
            Telephone = "abc",
            Email = "valid@test.com"
        });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly InMemoryDatabaseRoot _dbRoot = new();
    private readonly string _dbName = "IntegrationTestDb_" + Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Replace SQL Server with InMemory using explicit shared root
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_dbName, _dbRoot));
        });
    }
}
