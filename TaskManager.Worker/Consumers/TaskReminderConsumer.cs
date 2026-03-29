using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using TaskManager.API.Data;
using TaskManager.Worker;

namespace TaskManager.Worker.Consumers;

public class TaskReminderConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<TaskReminderConsumer> _logger;

    public TaskReminderConsumer(IServiceScopeFactory scopeFactory, IConfiguration config, ILogger<TaskReminderConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _logger = logger;
    }

    protected override async System.Threading.Tasks.Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var queueName = _config["RabbitMQ:QueueName"] ?? "task-reminders";

        IConnection? connection = null;
        IModel? channel = null;

        // Retry connection until RabbitMQ is available
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var factory = RabbitMqHelper.BuildConnectionFactory(_config);
                connection = factory.CreateConnection();
                channel = connection.CreateModel();
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RabbitMQ not available, retrying in 5s...");
                await System.Threading.Tasks.Task.Delay(5000, stoppingToken);
            }
        }

        if (channel == null || stoppingToken.IsCancellationRequested) return;

        channel.QueueDeclare(queue: queueName, durable: true, exclusive: false, autoDelete: false);
        channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new EventingBasicConsumer(channel);
        consumer.Received += async (_, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);
                var msg = JsonSerializer.Deserialize<TaskMessage>(json);

                if (msg == null)
                {
                    channel.BasicAck(ea.DeliveryTag, multiple: false);
                    return;
                }

                // Idempotent guard: re-check NotifiedAt in DB
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var task = await db.Tasks.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(t => t.Id == msg.Id);

                if (task?.NotifiedAt != null)
                    _logger.LogInformation("Hi, your Task is due: {Title} (Id: {Id})", task.Title, task.Id);
                else
                    _logger.LogWarning("Task {Id} not found or NotifiedAt not set — discarding.", msg.Id);

                channel.BasicAck(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message.");
                channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
            }
        };

        channel.BasicConsume(queue: queueName, autoAck: false, consumer: consumer);

        await System.Threading.Tasks.Task.Delay(Timeout.Infinite, stoppingToken);

        channel.Close();
        connection?.Close();
    }

}
