using System.Text.Json;
using ArchitecturalHomework.Outbox;
using ArchitecturalHomework.Services;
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

        AsyncEventingBasicConsumer consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += (sender, args) => HandleMessageAsync(sender, args, stoppingToken);
        
        await channel.BasicConsumeAsync(queue: "orders", autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task HandleMessageAsync(object sender, BasicDeliverEventArgs args, CancellationToken token)
    {
        OutboxMessage? message = JsonSerializer.Deserialize<OutboxMessage>(args.Body.Span);
       _logger.LogInformation($"Received message: {message}");
       
       using IServiceScope scope = _serviceProvider.CreateScope();

       ReservationService reservationService = scope.ServiceProvider.GetRequiredService<ReservationService>();
       
       AsyncEventingBasicConsumer consumer = (AsyncEventingBasicConsumer)sender;

       if (message == null)
       {
           await consumer.Channel.BasicNackAsync(args.DeliveryTag, multiple: false, false, cancellationToken: token);
           return;
       }
         
       
       bool successfully = await reservationService.Reservation(message, token);

       if (successfully)
       {    
           await consumer.Channel.BasicAckAsync(args.DeliveryTag, multiple: false, cancellationToken: token);
           return;
       }
       
       await consumer.Channel.BasicNackAsync(args.DeliveryTag, multiple: false, false, cancellationToken: token);
    }
}