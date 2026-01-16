// ============================================================================
// BulkUpload.cs - Entidad principal para carga masiva
// Representa un archivo subido para procesamiento masivo
// ============================================================================

namespace Control.Domain.Entities;

/// <summary>
/// Entidad que representa una carga masiva de datos.
/// Contiene información del archivo, estado de procesamiento y métricas.
/// </summary>
public class BulkUpload
{
    /// <summary>
    /// Identificador único de la carga
    /// </summary>
    public Guid Id { get; private set; }
    
    /// <summary>
    /// ID del usuario que realizó la carga
    /// </summary>
    public Guid UserId { get; private set; }
    
    /// <summary>
    /// Nombre original del archivo subido
    /// </summary>
    public string FileName { get; private set; } = string.Empty;
    
    /// <summary>
    /// Referencia al archivo en SeaweedFS (fid)
    /// </summary>
    public string FileReference { get; private set; } = string.Empty;
    
    /// <summary>
    /// Estado actual del procesamiento
    /// </summary>
    public BulkUploadStatus Status { get; private set; }
    
    /// <summary>
    /// Total de registros en el archivo
    /// </summary>
    public int TotalRecords { get; private set; }
    
    /// <summary>
    /// Registros procesados exitosamente
    /// </summary>
    public int ProcessedRecords { get; private set; }
    
    /// <summary>
    /// Registros que fallaron durante el procesamiento
    /// </summary>
    public int FailedRecords { get; private set; }
    
    /// <summary>
    /// Detalles de errores ocurridos durante el procesamiento
    /// </summary>
    public string? ErrorDetails { get; private set; }
    
    /// <summary>
    /// Fecha y hora de creación
    /// </summary>
    public DateTime CreatedAt { get; private set; }
    
    /// <summary>
    /// Fecha y hora de última actualización
    /// </summary>
    public DateTime UpdatedAt { get; private set; }

    // Constructor privado para EF Core
    private BulkUpload() { }

    /// <summary>
    /// Crea una nueva instancia de BulkUpload
    /// </summary>
    public static BulkUpload Create(Guid userId, string fileName, string fileReference)
    {
        return new BulkUpload
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FileName = fileName,
            FileReference = fileReference,
            Status = BulkUploadStatus.Pending,
            TotalRecords = 0,
            ProcessedRecords = 0,
            FailedRecords = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Marca la carga como en procesamiento
    /// </summary>
    public void StartProcessing(int totalRecords)
    {
        Status = BulkUploadStatus.Processing;
        TotalRecords = totalRecords;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Actualiza el progreso del procesamiento
    /// </summary>
    public void UpdateProgress(int processedRecords, int failedRecords)
    {
        ProcessedRecords = processedRecords;
        FailedRecords = failedRecords;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Marca la carga como completada
    /// </summary>
    public void Complete()
    {
        Status = BulkUploadStatus.Completed;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Marca la carga como fallida
    /// </summary>
    public void Fail(string errorDetails)
    {
        Status = BulkUploadStatus.Failed;
        ErrorDetails = errorDetails;
        UpdatedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Estados posibles de una carga masiva
/// </summary>
public enum BulkUploadStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3
}
