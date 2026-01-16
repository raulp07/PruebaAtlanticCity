// ============================================================================
// IEventBus.cs - Interfaz para el bus de eventos
// Define el contrato para publicación de mensajes en RabbitMQ
// ============================================================================

namespace Control.Application.Interfaces;

/// <summary>
/// Interfaz para el bus de eventos/mensajes.
/// Abstrae las operaciones de publicación en RabbitMQ.
/// </summary>
public interface IEventBus
{
    /// <summary>
    /// Publica un evento en el bus de mensajes
    /// </summary>
    /// <typeparam name="T">Tipo del evento</typeparam>
    /// <param name="event">Evento a publicar</param>
    /// <param name="routingKey">Clave de enrutamiento opcional</param>
    Task PublishAsync<T>(
        T @event, 
        string? routingKey = null,
        CancellationToken cancellationToken = default) where T : class;
    
    /// <summary>
    /// Publica un evento con reintentos usando Polly
    /// </summary>
    Task PublishWithRetryAsync<T>(
        T @event,
        string? routingKey = null,
        int maxRetries = 3,
        CancellationToken cancellationToken = default) where T : class;
}
