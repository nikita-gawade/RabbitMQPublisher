using System.Text.Json;
using RabbitMQ.Client;

namespace Communication.Api.Services;

public class RabbitMqPublisher : IAsyncDisposable
{
    private readonly ConnectionFactory _factory;
    private readonly string _exchange;
    private readonly string _routingKey;

    private IConnection? _connection;
    private IChannel? _channel;

    private readonly SemaphoreSlim _lock = new(1, 1);

    public RabbitMqPublisher(IConfiguration configuration)
    {
        var settings = configuration.GetSection("RabbitMQ");

        _factory = new ConnectionFactory
        {
            HostName = settings["HostName"]!,
            Port = int.Parse(settings["Port"]!),
            UserName = settings["UserName"]!,
            Password = settings["Password"]!,
            VirtualHost = settings["VirtualHost"]!
        };

        _exchange = settings["Exchange"]!;
        _routingKey = settings["RoutingKey"]!;
    }

    public async Task PublishAsync<T>(
        T message,
        string messageId,
        CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);

        try
        {
            if (_connection == null)
            {
                _connection = await _factory.CreateConnectionAsync(
                    "Communication.Api");
            }

            if (_channel == null)
            {
                _channel = await _connection.CreateChannelAsync();
            }

            byte[] body = JsonSerializer.SerializeToUtf8Bytes(message);

            var properties = new BasicProperties
            {
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                MessageId = messageId
            };

            await _channel.BasicPublishAsync(
                exchange: _exchange,
                routingKey: _routingKey,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken
            );
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel != null)
            await _channel.DisposeAsync();

        if (_connection != null)
            await _connection.DisposeAsync();

        _lock.Dispose();
    }
}