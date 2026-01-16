// ============================================================================
// BulkUploadEvents.cs - Eventos de dominio para carga masiva
// Define los eventos que se publican en RabbitMQ
// ============================================================================

namespace Control.Application.Events;

/// <summary>
/// Evento base para cargas masivas
/// </summary>
public abstract record BulkUploadEvent
{
    public Guid BulkUploadId { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Evento publicado cuando se crea una nueva carga masiva.
/// El Worker consume este evento para iniciar el procesamiento.
/// </summary>
public record BulkUploadCreatedEvent : BulkUploadEvent
{
    /// <summary>
    /// ID del usuario que creó la carga
    /// </summary>
    public Guid UserId { get; init; }
    
    /// <summary>
    /// Nombre del archivo subido
    /// </summary>
    public string FileName { get; init; } = string.Empty;
    
    /// <summary>
    /// Referencia al archivo en SeaweedFS
    /// </summary>
    public string FileReference { get; init; } = string.Empty;
}

/// <summary>
/// Evento publicado cuando se actualiza el progreso de procesamiento
/// </summary>
public record BulkUploadProgressEvent : BulkUploadEvent
{
    public int TotalRecords { get; init; }
    public int ProcessedRecords { get; init; }
    public int FailedRecords { get; init; }
    public double ProgressPercentage { get; init; }
}

/// <summary>
/// Evento publicado cuando se completa el procesamiento
/// </summary>
public record BulkUploadCompletedEvent : BulkUploadEvent
{
    public Guid UserId { get; init; }
    public string FileName { get; init; } = string.Empty;
    public int TotalRecords { get; init; }
    public int ProcessedRecords { get; init; }
    public int FailedRecords { get; init; }
    
    /// <summary>
    /// Email del usuario para notificación
    /// </summary>
    public string? UserEmail { get; init; }
}

/// <summary>
/// Evento publicado cuando falla el procesamiento
/// </summary>
public record BulkUploadFailedEvent : BulkUploadEvent
{
    public Guid UserId { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string ErrorDetails { get; init; } = string.Empty;
    
    /// <summary>
    /// Email del usuario para notificación
    /// </summary>
    public string? UserEmail { get; init; }
}
