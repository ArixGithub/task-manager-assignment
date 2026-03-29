using RabbitMQ.Client;

namespace TaskManager.Worker;

public static class RabbitMqHelper
{
    public static ConnectionFactory BuildConnectionFactory(IConfiguration config) => new()
    {
        HostName = config["RabbitMQ:Host"] ?? "localhost",
        Port = config.GetValue<int>("RabbitMQ:Port", 5672),
        UserName = config["RabbitMQ:Username"] ?? "guest",
        Password = config["RabbitMQ:Password"] ?? "guest"
    };
}

public record TaskMessage(int Id, string Title);
