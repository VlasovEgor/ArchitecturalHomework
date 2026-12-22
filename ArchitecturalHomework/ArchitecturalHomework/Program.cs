using ArchitecturalHomework;
using ArchitecturalHomework.Payment;
using ArchitecturalHomework.Repositories;
using ArchitecturalHomework.Saga;
using ArchitecturalHomework.Services;
using Polly;
using Polly.Retry;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<IOrderRepository, StoreRepository>();
builder.Services.AddScoped<IOutboxRepository, StoreRepository>();
builder.Services.AddScoped<IInboxRepository, StoreRepository>();
builder.Services.AddScoped<IOrderSagaRepository, StoreRepository>();
builder.Services.AddTransient<PurchaseService>();
builder.Services.AddTransient<DiscountService>();

builder.Services.AddSingleton<OrderSagaConfiguration>();
builder.Services.AddScoped<OrderSagaOrchestrator>();

builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddScoped<IShipmentService, ShipmentService>();

builder.Services.AddTransient<PaymentRouter>();
builder.Services.AddKeyedTransient<IPaymentProvider, SbpPaymentProvider>("Sbp");
builder.Services.AddKeyedTransient<IPaymentProvider, CryptoPaymentProvider>("Crypto");
builder.Services.AddKeyedTransient<IPaymentProvider, CardPaymentProvider>("Card");
builder.Services.AddKeyedTransient<IPaymentProvider, PayPalPaymentProvider>("PayPal");

builder.Services.AddSingleton<IIdempotencyStore, IdempotencyStore>();

builder.Services.AddHostedService<OutboxPublisher>();
builder.Services.AddHostedService<BackgroundConsumer>();

builder.Services.AddDbContext<StoreDbContext>();

builder.Services.AddSingleton<ConnectionFactory>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();

    return new ConnectionFactory
    {
        HostName = config["RabbitMQ:HostName"]!,
        Port = config.GetValue<int>("RabbitMQ:Port"),
        UserName = config["RabbitMQ:UserName"]!,
        Password = config["RabbitMQ:Password"]!
    };
});

builder.Services.AddSingleton<ResiliencePipeline>(provider =>
{
    ILogger<OrderSagaOrchestrator> logger = provider.GetRequiredService<ILogger<OrderSagaOrchestrator>>();

    return new ResiliencePipelineBuilder().AddRetry(new RetryStrategyOptions
        {
            ShouldHandle = new PredicateBuilder().Handle<TransientServiceException>(),

            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromSeconds(1),
            BackoffType = DelayBackoffType.Exponential,

            OnRetry = args =>
            {
                logger.LogWarning("Retry {Attempt} after {Delay} seconds", args.AttemptNumber + 1, args.RetryDelay.TotalSeconds);
                return ValueTask.CompletedTask;
            }
        })
        .Build();
});


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

using (IServiceScope scope = app.Services.CreateScope())
{
    StoreDbContext dbContext = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
     
    DbSeeder seeder = new DbSeeder();
    await seeder.Seed(dbContext);
}

app.Run();