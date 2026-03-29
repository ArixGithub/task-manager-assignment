using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using TaskManager.API.Data;
using TaskManager.API.Models.Entities;
using EntityTaskStatus = TaskManager.API.Models.Entities.TaskStatus;

namespace TaskManager.Worker.Workers;

public class OverdueTaskWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<OverdueTaskWorker> _logger;

    public OverdueTaskWorker(IServiceScopeFactory scopeFactory, IConfiguration config, ILogger<OverdueTaskWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _logger = logger;
    }

    protected override async System.Threading.Tasks.Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSeconds = _config.GetValue<int>("Worker:PollingIntervalSeconds", 60);
        var queueName = _config["RabbitMQ:QueueName"] ?? "task-reminders";

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishOverdueTasksAsync(queueName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during overdue task publishing.");
            }

            await System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken);
        }
    }

    private async System.Threading.Tasks.Task PublishOverdueTasksAsync(string queueName)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var doneCancelled = new[] { EntityTaskStatus.Done, EntityTaskStatus.Cancelled };

        // Find overdue, unnotified, active tasks — atomic update WHERE NotifiedAt IS NULL
        var tasks = await db.Tasks
            .Where(t => t.DueDate < DateTime.UtcNow
                     && !t.IsDeleted
                     && t.NotifiedAt == null
                     && !doneCancelled.Contains(t.Status))
            .ToListAsync();

        if (tasks.Count == 0) return;

        var factory = RabbitMqHelper.BuildConnectionFactory(_config);
        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();

        channel.QueueDeclare(queue: queueName, durable: true, exclusive: false, autoDelete: false);

        foreach (var task in tasks)
        {
            // Atomic: only update if NotifiedAt is still null
            var updated = await db.Tasks
                .Where(t => t.Id == task.Id && t.NotifiedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.NotifiedAt, DateTime.UtcNow));

            if (updated == 0) continue; // Another instance already handled it

            var message = JsonSerializer.Serialize(new { task.Id, task.Title });
            var body = Encoding.UTF8.GetBytes(message);

            var props = channel.CreateBasicProperties();
            props.Persistent = true;

            channel.BasicPublish(exchange: "", routingKey: queueName, basicProperties: props, body: body);
            _logger.LogInformation("Published overdue task {Id}: {Title}", task.Id, task.Title);
        }
    }

}
