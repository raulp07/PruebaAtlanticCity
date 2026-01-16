// ============================================================================
// IUploadedRecordRepository.cs - Interfaz del repositorio de registros
// Define el contrato para operaciones de persistencia de UploadedRecord
// ============================================================================

using Control.Domain.Entities;

namespace Control.Domain.Interfaces;

/// <summary>
/// Interfaz del repositorio para operaciones de persistencia de UploadedRecord.
/// Permite agregar registros en lote para optimizar el rendimiento.
/// </summary>
public interface IUploadedRecordRepository
{
    /// <summary>
    /// Obtiene registros por ID de carga masiva
    /// </summary>
    Task<IEnumerable<UploadedRecord>> GetByBulkUploadIdAsync(
        Guid bulkUploadId, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene registros paginados de una carga masiva
    /// </summary>
    Task<(IEnumerable<UploadedRecord> Items, int TotalCount)> GetPagedByBulkUploadIdAsync(
        Guid bulkUploadId,
        int pageNumber,
        int pageSize,
        bool? onlyFailed = null,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Agrega múltiples registros en lote (bulk insert)
    /// </summary>
    Task AddRangeAsync(
        IEnumerable<UploadedRecord> records, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Cuenta registros exitosos de una carga
    /// </summary>
    Task<int> CountSuccessAsync(Guid bulkUploadId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Cuenta registros fallidos de una carga
    /// </summary>
    Task<int> CountFailedAsync(Guid bulkUploadId, CancellationToken cancellationToken = default);
}
