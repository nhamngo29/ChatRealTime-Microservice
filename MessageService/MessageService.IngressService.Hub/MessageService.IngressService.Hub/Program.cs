using MessageService.IngressService.Hub.Configuration;
using MessageService.IngressService.Hub.GrpcServices;
using MessageService.IngressService.Hub.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddGrpc();

// Configure RabbitMQ settings
builder.Services.Configure<RabbitMqSettings>(
    builder.Configuration.GetSection(RabbitMqSettings.SectionName));

// Register message publisher as singleton for connection reuse
builder.Services.AddSingleton<IMessagePublisher, RabbitMqMessagePublisher>();

var app = builder.Build();

// Map gRPC services
app.MapGrpcService<MessageIngressService>();

app.MapGet("/", () => "Message Ingress Service - gRPC endpoint. Use a gRPC client to communicate.");

app.Run();
