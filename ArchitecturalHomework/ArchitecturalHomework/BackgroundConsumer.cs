using System.Text.Json;
using ArchitecturalHomework.Outbox;
using ArchitecturalHomework.Repositories;
using ArchitecturalHomework.Saga;
using ArchitecturalHomework.Services;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ArchitecturalHomework;

public class BackgroundConsumer:BackgroundService
{   
    private readonly ConnectionFactory _connectionFactory;
    private readonly ILogger<AsyncEventingBasicConsumer> _logger;
    private readonly IServiceProvider _serviceProvider;
    
    public BackgroundConsumer(ConnectionFactory connectionFactory, ILogger<AsyncEventingBasicConsumer> logger, IServiceProvider serviceProvider)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
        _serviceProvider = serviceProvider;
    }
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using IConnection connection = await _connectionFactory.CreateConnectionAsync(stoppingToken);
        
        await using IChannel channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        
        await channel.ExchangeDeclareAsync(exchange: "orders.dlx", type: ExchangeType.Direct, durable: true,
            autoDelete: false, cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(queue: "orders.dlq", durable: true, exclusive: false,
            autoDelete: false, cancellationToken: stoppingToken);

        await channel.QueueBindAsync(queue: "orders.dlq", exchange: "orders.dlx", routingKey: "orders.failed",
            cancellationToken: stoppingToken);

        AsyncEventingBasicConsumer consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += (sender, args) => HandleMessageAsync(sender, args, stoppingToken);
        
        await channel.BasicConsumeAsync(queue: "orders", autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task HandleMessageAsync(object sender, BasicDeliverEventArgs args, CancellationToken token)
    {
        AsyncEventingBasicConsumer consumer = (AsyncEventingBasicConsumer)sender;

        try
        {   
            OutboxMessage message = JsonSerializer.Deserialize<OutboxMessage>(args.Body.Span) ?? throw new JsonException("Invalid outbox message.");
            
            if (string.IsNullOrWhiteSpace(message.Payload))
                throw new JsonException("Empty payload.");
            
            OrderCreated orderCreated = JsonSerializer.Deserialize<OrderCreated>(message.Payload) ?? throw new 
                JsonException("Invalid OrderCreated event.");

            if (message.Id == Guid.Empty || orderCreated.OrderId == Guid.Empty || 
                orderCreated.CustomerId == Guid.Empty || string.IsNullOrWhiteSpace(orderCreated.PaymentMethod))
            {
                throw new JsonException("Invalid message data.");
            }
            
            await ProcessOrderAsync(message.Id, orderCreated, token);
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            _logger.LogError(exception, "Message processing failed");

            await consumer.Channel.BasicNackAsync(
                args.DeliveryTag, false, false, token);

            return;
        }

        await consumer.Channel.BasicAckAsync(args.DeliveryTag, false, token);

       
    }

    private async Task ProcessOrderAsync(Guid messageId, OrderCreated orderCreated, CancellationToken token)
    {
        await using AsyncServiceScope scope = _serviceProvider.CreateAsyncScope();

        IServiceProvider provider = scope.ServiceProvider;

        StoreDbContext context = provider.GetRequiredService<StoreDbContext>();
        IInboxRepository inbox = provider.GetRequiredService<IInboxRepository>();
        OrderSagaOrchestrator orchestrator = provider.GetRequiredService<OrderSagaOrchestrator>();

        long key = BitConverter.ToInt64(orderCreated.OrderId.ToByteArray());

        await context.Database.OpenConnectionAsync(token);

        await context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_lock({key})", token);

        try
        {
            if (await inbox.HasMessage(messageId, token))
                return;

            await orchestrator.StartAsync(orderCreated, token);

            await inbox.SetMessage(messageId, token);
        }
        finally
        {
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_unlock({key})", CancellationToken.None);
        }
    }
}