// ============================================================================
// BulkUploadWorker.cs - Background Service para procesar archivos
// Consume mensajes de RabbitMQ y procesa archivos Excel
// ============================================================================

using System.Text;
using System.Text.Json;
using Control.Application.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Worker.Application.Interfaces;

namespace Worker.Service;

/// <summary>
/// Background Service que consume mensajes de RabbitMQ para procesar cargas masivas.
/// Ejecuta el procesamiento de archivos Excel en segundo plano.
/// </summary>
public class BulkUploadWorker : BackgroundService
{
    private readonly ILogger<BulkUploadWorker> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMQWorkerOptions _options;
    private IConnection? _connection;
    private IChannel? _channel;

    public BulkUploadWorker(
        ILogger<BulkUploadWorker> logger,
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMQWorkerOptions> options)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("BulkUploadWorker starting...");

        await InitializeRabbitMQAsync();

        var consumer = new AsyncEventingBasicConsumer(_channel!);
        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);

            _logger.LogInformation("Message received. RoutingKey: {RoutingKey}", ea.RoutingKey);

            try
            {
                var uploadEvent = JsonSerializer.Deserialize<BulkUploadCreatedEvent>(message,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (uploadEvent != null)
                {
                    await ProcessBulkUploadAsync(uploadEvent, stoppingToken);
                }

                // Confirmar procesamiento exitoso
                await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message");

                // Rechazar y reencolar (con límite de reintentos)
                await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        await _channel!.BasicConsumeAsync(
            queue: _options.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation("BulkUploadWorker started. Listening for messages...");

        // Mantener el worker activo
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task InitializeRabbitMQAsync()
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost
        };

        _connection = await factory.CreateConnectionAsync();
        _channel = await _connection.CreateChannelAsync();

        // Declarar exchange
        await _channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false);

        // Declarar cola
        await _channel.QueueDeclareAsync(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                { "x-dead-letter-exchange", $"{_options.ExchangeName}.dlx" },
                { "x-dead-letter-routing-key", "bulk-upload.failed" }
            });

        // Vincular cola al exchange
        await _channel.QueueBindAsync(
            queue: _options.QueueName,
            exchange: _options.ExchangeName,
            routingKey: "bulk-upload.created");

        // Prefetch: procesar de a 1 mensaje
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

        _logger.LogInformation("RabbitMQ connection initialized. Queue: {Queue}", _options.QueueName);
    }

    private async Task ProcessBulkUploadAsync(BulkUploadCreatedEvent uploadEvent, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Processing bulk upload. Id: {BulkUploadId}, File: {FileName}",
            uploadEvent.BulkUploadId, uploadEvent.FileName);

        using var scope = _scopeFactory.CreateScope();
        var processingService = scope.ServiceProvider.GetRequiredService<IBulkUploadProcessingService>();

        try
        {
            await processingService.ProcessAsync(uploadEvent, cancellationToken);

            _logger.LogInformation(
                "Bulk upload processed successfully. Id: {BulkUploadId}",
                uploadEvent.BulkUploadId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing bulk upload. Id: {BulkUploadId}",
                uploadEvent.BulkUploadId);

            await processingService.MarkAsFailedAsync(uploadEvent.BulkUploadId, ex.Message, cancellationToken);
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("BulkUploadWorker stopping...");

        if (_channel != null)
        {
            await _channel.CloseAsync();
            _channel.Dispose();
        }

        if (_connection != null)
        {
            await _connection.CloseAsync();
            _connection.Dispose();
        }

        await base.StopAsync(cancellationToken);
    }
}

/// <summary>
/// Configuración del Worker para RabbitMQ
/// </summary>
public class RabbitMQWorkerOptions
{
    public const string SectionName = "RabbitMQ";

    public string HostName { get; set; } = "rabbitmq";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string ExchangeName { get; set; } = "bulk-upload-exchange";
    public string QueueName { get; set; } = "bulk-upload-queue";
}
