
using Communication.Api.Models;
using Communication.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Register Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register RabbitMQ publisher
builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();

// Enable Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => "Communication API is running");

app.MapPost("/api/communications/email",
    async (
        EmailRequest request,
        RabbitMqPublisher publisher,
        CancellationToken cancellationToken) =>
    {
        if (string.IsNullOrWhiteSpace(request.To))
            return Results.BadRequest("Recipient email is required.");

        if (string.IsNullOrWhiteSpace(request.Subject))
            return Results.BadRequest("Subject is required.");

        string requestId = string.IsNullOrWhiteSpace(request.RequestId)
            ? Guid.NewGuid().ToString("N")
            : request.RequestId;

        var emailMessage = new
        {
            RequestId = requestId,
            request.To,
            request.Subject,
            request.Body,
            request.LetterId,
            CreatedAt = DateTime.UtcNow
        };

        await publisher.PublishAsync(
            emailMessage,
            requestId,
            cancellationToken);

        return Results.Json(
            new
            {
                Message = "Email request published successfully",
                RequestId = requestId,
                Queue = "sendmail"
            },
            statusCode: StatusCodes.Status202Accepted);
    });

app.Run();
