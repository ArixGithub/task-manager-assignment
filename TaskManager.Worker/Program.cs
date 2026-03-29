using Microsoft.EntityFrameworkCore;
using TaskManager.API.Data;
using TaskManager.Worker.Consumers;
using TaskManager.Worker.Workers;

var builder = Host.CreateApplicationBuilder(args);

// Share connection string from API appsettings
builder.Configuration.AddJsonFile(
    Path.Combine(AppContext.BaseDirectory, "..", "TaskManager.API", "appsettings.json"),
    optional: true);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHostedService<OverdueTaskWorker>();
builder.Services.AddHostedService<TaskReminderConsumer>();

var host = builder.Build();
host.Run();
