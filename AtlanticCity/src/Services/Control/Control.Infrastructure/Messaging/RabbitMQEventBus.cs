// ============================================================================
// RabbitMQEventBus.cs - Implementación del bus de eventos con RabbitMQ
// Publicación de mensajes con políticas de resiliencia usando Polly
// ============================================================================

using System.Text;
using System.Text.Json;
using Control.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using RabbitMQ.Client;

namespace Control.Infrastructure.Messaging;

/// <summary>
/// Configuración para RabbitMQ
/// </summary>
public class RabbitMQOptions
{
    public const string SectionName = "RabbitMQ";
    
    public string HostName { get; set; } = "rabbitmq";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string ExchangeName { get; set; } = "bulk-upload-exchange";
}

/// <summary>
/// Implementación del bus de eventos usando RabbitMQ.
/// Incluye políticas de Circuit Breaker y Retry con Polly.
/// </summary>
public class RabbitMQEventBus : IEventBus, IDisposable
{
    private readonly RabbitMQOptions _options;
    private readonly ILogger<RabbitMQEventBus> _logger;
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private readonly ResiliencePipeline _resiliencePipeline;
    private bool _disposed;

    public RabbitMQEventBus(
        IOptions<RabbitMQOptions> options,
        ILogger<RabbitMQEventBus> logger)
    {
        _options = options.Value;
        _logger = logger;

        // Configurar conexión a RabbitMQ
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost
        };

        _connection = factory.CreateConnectionAsync().GetAwaiter().GetResult();
        _channel = _connection.CreateChannelAsync().GetAwaiter().GetResult();

        // Declarar el exchange
        _channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false).GetAwaiter().GetResult();

        // Configurar políticas de resiliencia con Polly
        _resiliencePipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromSeconds(1),
                BackoffType = DelayBackoffType.Exponential,
                OnRetry = args =>
                {
                    _logger.LogWarning(
                        "Retry {RetryCount} for RabbitMQ publish after {Delay}ms",
                        args.AttemptNumber,
                        args.RetryDelay.TotalMilliseconds);
                    return ValueTask.CompletedTask;
                }
            })
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = 0.5,
                SamplingDuration = TimeSpan.FromSeconds(30),
                MinimumThroughput = 5,
                BreakDuration = TimeSpan.FromSeconds(30),
                OnOpened = args =>
                {
                    _logger.LogError("Circuit breaker OPENED for RabbitMQ");
                    return ValueTask.CompletedTask;
                },
                OnClosed = args =>
                {
                    _logger.LogInformation("Circuit breaker CLOSED for RabbitMQ");
                    return ValueTask.CompletedTask;
                }
            })
            .Build();

        _logger.LogInformation("RabbitMQ EventBus initialized. Exchange: {Exchange}", _options.ExchangeName);
    }

    /// <inheritdoc/>
    public async Task PublishAsync<T>(
        T @event,
        string? routingKey = null,
        CancellationToken cancellationToken = default) where T : class
    {
        var message = JsonSerializer.Serialize(@event, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        var body = Encoding.UTF8.GetBytes(message);
        var key = routingKey ?? typeof(T).Name.ToLowerInvariant();

        var properties = new BasicProperties
        {
            DeliveryMode = DeliveryModes.Persistent,
            ContentType = "application/json",
            Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        };

        await _channel.BasicPublishAsync(
            exchange: _options.ExchangeName,
            routingKey: key,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "Event published to RabbitMQ. Type: {EventType}, RoutingKey: {RoutingKey}",
            typeof(T).Name,
            key);
    }

    /// <inheritdoc/>
    public async Task PublishWithRetryAsync<T>(
        T @event,
        string? routingKey = null,
        int maxRetries = 3,
        CancellationToken cancellationToken = default) where T : class
    {
        await _resiliencePipeline.ExecuteAsync(
            async token => await PublishAsync(@event, routingKey, token),
            cancellationToken);
    }

    public void Dispose()
    {
        if (_disposed) return;

        _channel?.Dispose();
        _connection?.Dispose();
        _disposed = true;

        _logger.LogInformation("RabbitMQ EventBus disposed");
    }
}
