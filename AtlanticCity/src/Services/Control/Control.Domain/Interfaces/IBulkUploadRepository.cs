// ============================================================================
// IBulkUploadRepository.cs - Interfaz del repositorio de cargas masivas
// Define el contrato para operaciones de persistencia de BulkUpload
// ============================================================================

using Control.Domain.Entities;

namespace Control.Domain.Interfaces;

/// <summary>
/// Interfaz del repositorio para operaciones de persistencia de BulkUpload.
/// Implementa el patrón Repository para desacoplar el dominio de la infraestructura.
/// </summary>
public interface IBulkUploadRepository
{
    /// <summary>
    /// Obtiene una carga masiva por su ID
    /// </summary>
    Task<BulkUpload?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todas las cargas de un usuario específico
    /// </summary>
    Task<IEnumerable<BulkUpload>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene cargas masivas paginadas
    /// </summary>
    Task<(IEnumerable<BulkUpload> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Guid? userId = null,
        BulkUploadStatus? status = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega una nueva carga masiva
    /// </summary>
    Task<BulkUpload> AddAsync(BulkUpload bulkUpload, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una carga masiva existente
    /// </summary>
    Task UpdateAsync(BulkUpload bulkUpload, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina una carga masiva
    /// </summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
