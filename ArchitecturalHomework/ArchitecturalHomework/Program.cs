using ArchitecturalHomework;
using ArchitecturalHomework.Payment;
using ArchitecturalHomework.Repositories;
using ArchitecturalHomework.Services;
using Microsoft.EntityFrameworkCore;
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
builder.Services.AddTransient<PurchaseService>();
builder.Services.AddTransient<DiscountService>();

builder.Services.AddTransient<PaymentService>();
builder.Services.AddTransient<PaymentRouter>();
builder.Services.AddTransient<ReservationService>();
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