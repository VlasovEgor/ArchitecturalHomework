using System.Text;
using System.Text.Json;
using ArchitecturalHomework.Outbox;
using ArchitecturalHomework.Repositories;
using RabbitMQ.Client;

namespace ArchitecturalHomework.Services;

public class OutboxPublisher: BackgroundService
{   
    private readonly IServiceProvider _serviceProvider;
    private readonly ConnectionFactory _connectionFactory;

    private readonly Dictionary<string, object?> _arguments = new Dictionary<string, object?>
    {
        { "x-dead-letter-exchange", "orders.dlx" },
        { "x-dead-letter-routing-key", "orders.failed" }
    };


    public OutboxPublisher(IServiceProvider serviceProvider, ConnectionFactory connectionFactory)
    {
        _serviceProvider = serviceProvider;
        _connectionFactory = connectionFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {   
        await using IConnection connection = await _connectionFactory.CreateConnectionAsync(stoppingToken);

        
        CreateChannelOptions options = new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
        
        await using IChannel channel = await connection.CreateChannelAsync(options, cancellationToken: stoppingToken);
        
        await channel.QueueDeclareAsync(queue: "orders", durable: true, exclusive: false,
            autoDelete: false, arguments: _arguments, cancellationToken: stoppingToken);
        
        BasicProperties properties = new BasicProperties
        {
            Persistent = true
        };
        
        using (PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromSeconds(5)))
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {   
                using IServiceScope scope = _serviceProvider.CreateScope();

                IOutboxRepository repository = scope.ServiceProvider.GetRequiredService<IOutboxRepository>();
                
                List<OutboxMessage> unprocessedMessages = await repository.GetUnprocessedOutboxMessages
                     (stoppingToken);

                foreach (OutboxMessage message in unprocessedMessages)
                {
                    await channel.BasicPublishAsync(exchange: string.Empty, routingKey: "orders", mandatory: true, 
                        body: JsonSerializer.SerializeToUtf8Bytes(message), basicProperties: properties, cancellationToken: 
                        stoppingToken);
                    
                    await repository.MarkOutboxMessageAsProcessed(message, stoppingToken);
                }
                
            }
        }
    }
}