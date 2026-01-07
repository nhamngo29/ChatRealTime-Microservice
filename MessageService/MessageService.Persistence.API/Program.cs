using MessageService.Persistence.API.Configuration;
using MessageService.Persistence.API.Workers;
using MessageService.Persistence.Application;
using MessageService.Persistence.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Configure RabbitMQ settings
builder.Services.Configure<RabbitMqSettings>(
    builder.Configuration.GetSection(RabbitMqSettings.SectionName));

// Add Application layer services (MediatR, FluentValidation, etc.)
builder.Services.AddApplication();

// Add Infrastructure layer services (MongoDB, repositories)
builder.Services.AddInfrastructure(builder.Configuration);

// Add background worker for message consumption
builder.Services.AddHostedService<MessageConsumerWorker>();

var app = builder.Build();

// Initialize infrastructure (create MongoDB indexes)
await app.Services.InitializeInfrastructureAsync();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
