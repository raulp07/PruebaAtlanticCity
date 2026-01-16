// ============================================================================
// IBulkUploadService.cs - Interfaz del servicio de aplicación
// Define el contrato para los casos de uso de carga masiva
// ============================================================================

using Control.Application.DTOs;

namespace Control.Application.Interfaces;

/// <summary>
/// Interfaz del servicio de aplicación para operaciones de carga masiva.
/// Encapsula la lógica de negocio y orquesta los repositorios y servicios externos.
/// </summary>
public interface IBulkUploadService
{
    /// <summary>
    /// Crea una nueva carga masiva: guarda archivo en SeaweedFS y publica evento
    /// </summary>
    Task<BulkUploadCreatedDto> CreateAsync(
        Guid userId, 
        CreateBulkUploadDto dto, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene una carga masiva por ID
    /// </summary>
    Task<BulkUploadDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene el estado actual de una carga
    /// </summary>
    Task<BulkUploadStatusDto?> GetStatusAsync(Guid id, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene cargas masivas de un usuario con paginación
    /// </summary>
    Task<PagedBulkUploadsDto> GetUserUploadsAsync(
        Guid userId,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene los registros procesados de una carga
    /// </summary>
    Task<PagedUploadedRecordsDto> GetRecordsAsync(
        Guid bulkUploadId,
        int pageNumber = 1,
        int pageSize = 50,
        bool? onlyFailed = null,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Cancela una carga en progreso (si es posible)
    /// </summary>
    Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken = default);
}
