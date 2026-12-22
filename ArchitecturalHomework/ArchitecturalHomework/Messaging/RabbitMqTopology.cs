using RabbitMQ.Client;

namespace ArchitecturalHomework;

public static class RabbitMqTopology
{
    public const string OrdersQueue = "orders";
    public const string DeadLetterExchange = "orders.dlx";
    public const string DeadLetterQueue = "orders.dlq";
    public const string DeadLetterRoutingKey = "orders.failed";

    public static async Task DeclareAsync(IChannel channel, CancellationToken token)
    {
        await channel.ExchangeDeclareAsync(exchange: DeadLetterExchange, type: ExchangeType.Direct,
            durable: true, autoDelete: false, cancellationToken: token);

        await channel.QueueDeclareAsync(queue: DeadLetterQueue, durable: true, exclusive: false,
            autoDelete: false, cancellationToken: token);

        await channel.QueueBindAsync(queue: DeadLetterQueue, exchange: DeadLetterExchange, 
            routingKey: DeadLetterRoutingKey, cancellationToken: token);

        Dictionary<string, object?> arguments = new()
        {
            ["x-dead-letter-exchange"] = DeadLetterExchange,
            ["x-dead-letter-routing-key"] = DeadLetterRoutingKey
        };

        await channel.QueueDeclareAsync(queue: OrdersQueue, durable: true, exclusive: false,
            autoDelete: false, arguments: arguments, cancellationToken: token);
    }
}