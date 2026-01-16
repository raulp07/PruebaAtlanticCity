// ============================================================================
// IFileStorageService.cs - Interfaz para almacenamiento de archivos
// Define el contrato para operaciones con SeaweedFS
// ============================================================================

namespace Control.Application.Interfaces;

/// <summary>
/// Interfaz para el servicio de almacenamiento de archivos.
/// Abstrae las operaciones con SeaweedFS.
/// </summary>
public interface IFileStorageService
{
    /// <summary>
    /// Sube un archivo al storage y retorna la referencia (fid)
    /// </summary>
    /// <param name="fileStream">Stream del archivo</param>
    /// <param name="fileName">Nombre del archivo</param>
    /// <param name="contentType">Tipo MIME del archivo</param>
    /// <returns>File ID (fid) del archivo en SeaweedFS</returns>
    Task<string> UploadAsync(
        Stream fileStream, 
        string fileName, 
        string contentType,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Descarga un archivo del storage
    /// </summary>
    /// <param name="fileReference">File ID (fid) del archivo</param>
    /// <returns>Stream del archivo</returns>
    Task<Stream> DownloadAsync(
        string fileReference, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Elimina un archivo del storage
    /// </summary>
    /// <param name="fileReference">File ID (fid) del archivo</param>
    Task DeleteAsync(
        string fileReference, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Verifica si un archivo existe
    /// </summary>
    Task<bool> ExistsAsync(
        string fileReference, 
        CancellationToken cancellationToken = default);
}
