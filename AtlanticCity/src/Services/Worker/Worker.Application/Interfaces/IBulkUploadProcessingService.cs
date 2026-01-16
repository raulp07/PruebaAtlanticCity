// ============================================================================
// IBulkUploadProcessingService.cs - Interfaz del servicio de procesamiento
// Define el contrato para procesar archivos Excel
// ============================================================================

using Control.Application.Events;

namespace Worker.Application.Interfaces;

/// <summary>
/// Interfaz del servicio de procesamiento de archivos.
/// Implementa la lógica de lectura de Excel y persistencia de registros.
/// </summary>
public interface IBulkUploadProcessingService
{
    /// <summary>
    /// Procesa un archivo de carga masiva
    /// </summary>
    Task ProcessAsync(BulkUploadCreatedEvent @event, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Marca una carga como fallida
    /// </summary>
    Task MarkAsFailedAsync(Guid bulkUploadId, string errorMessage, CancellationToken cancellationToken = default);
}
