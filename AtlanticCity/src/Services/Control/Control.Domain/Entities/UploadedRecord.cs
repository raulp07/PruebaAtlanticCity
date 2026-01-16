// ============================================================================
// UploadedRecord.cs - Entidad para registros individuales procesados
// Representa cada fila procesada de un archivo de carga masiva
// ============================================================================

namespace Control.Domain.Entities;

/// <summary>
/// Entidad que representa un registro individual procesado de una carga masiva.
/// Cada fila del archivo Excel se convierte en un UploadedRecord.
/// </summary>
public class UploadedRecord
{
    /// <summary>
    /// Identificador único del registro
    /// </summary>
    public Guid Id { get; private set; }
    
    /// <summary>
    /// ID de la carga masiva a la que pertenece
    /// </summary>
    public Guid BulkUploadId { get; private set; }
    
    /// <summary>
    /// Número de fila en el archivo original
    /// </summary>
    public int RowNumber { get; private set; }
    
    /// <summary>
    /// Datos del registro en formato JSON
    /// </summary>
    public string Data { get; private set; } = string.Empty;
    
    /// <summary>
    /// Indica si el registro fue procesado exitosamente
    /// </summary>
    public bool IsSuccess { get; private set; }
    
    /// <summary>
    /// Mensaje de error si el procesamiento falló
    /// </summary>
    public string? ErrorMessage { get; private set; }
    
    /// <summary>
    /// Fecha y hora de procesamiento
    /// </summary>
    public DateTime ProcessedAt { get; private set; }

    /// <summary>
    /// Navegación a BulkUpload
    /// </summary>
    public BulkUpload? BulkUpload { get; private set; }

    // Constructor privado para EF Core
    private UploadedRecord() { }

    /// <summary>
    /// Crea un registro procesado exitosamente
    /// </summary>
    public static UploadedRecord CreateSuccess(Guid bulkUploadId, int rowNumber, string data)
    {
        return new UploadedRecord
        {
            Id = Guid.NewGuid(),
            BulkUploadId = bulkUploadId,
            RowNumber = rowNumber,
            Data = data,
            IsSuccess = true,
            ProcessedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Crea un registro que falló durante el procesamiento
    /// </summary>
    public static UploadedRecord CreateFailed(Guid bulkUploadId, int rowNumber, string data, string errorMessage)
    {
        return new UploadedRecord
        {
            Id = Guid.NewGuid(),
            BulkUploadId = bulkUploadId,
            RowNumber = rowNumber,
            Data = data,
            IsSuccess = false,
            ErrorMessage = errorMessage,
            ProcessedAt = DateTime.UtcNow
        };
    }
}
