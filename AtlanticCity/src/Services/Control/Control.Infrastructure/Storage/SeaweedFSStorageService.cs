// ============================================================================
// SeaweedFSStorageService.cs - Cliente para SeaweedFS
// Implementación del servicio de almacenamiento de archivos
// ============================================================================

using System.Net.Http.Json;
using System.Text.Json;
using Control.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Control.Infrastructure.Storage;

/// <summary>
/// Configuración para SeaweedFS
/// </summary>
public class SeaweedFSOptions
{
    public const string SectionName = "SeaweedFS";

    /// <summary>
    /// URL del Master server de SeaweedFS
    /// </summary>
    public string MasterUrl { get; set; } = "http://seaweedfs-master:9333";

    /// <summary>
    /// URL del Volume server para acceso directo a archivos
    /// </summary>
    public string VolumeUrl { get; set; } = "http://seaweedfs-volume:8080";
}

/// <summary>
/// Implementación del servicio de almacenamiento usando SeaweedFS.
/// SeaweedFS proporciona almacenamiento distribuido de archivos de alto rendimiento.
/// </summary>
public class SeaweedFSStorageService : IFileStorageService
{
    private readonly HttpClient _httpClient;
    private readonly SeaweedFSOptions _options;
    private readonly ILogger<SeaweedFSStorageService> _logger;

    public SeaweedFSStorageService(
        HttpClient httpClient,
        IOptions<SeaweedFSOptions> options,
        ILogger<SeaweedFSStorageService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<string> UploadAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Solicitar un file id al Master
            var assignResponse = await _httpClient.GetFromJsonAsync<SeaweedAssignResponse>(
                $"{_options.MasterUrl}/dir/assign",
                cancellationToken);

            if (assignResponse == null || string.IsNullOrEmpty(assignResponse.Fid))
            {
                throw new InvalidOperationException("Failed to get file assignment from SeaweedFS");
            }

            // 2. Subir el archivo al Volume server asignado
            var uploadUrl = $"{_options.VolumeUrl}/{assignResponse.Fid}";

            using var content = new MultipartFormDataContent();
            using var streamContent = new StreamContent(fileStream);
            streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
            content.Add(streamContent, "file", fileName);

            var uploadResponse = await _httpClient.PostAsync(uploadUrl, content, cancellationToken);
            uploadResponse.EnsureSuccessStatusCode();

            _logger.LogInformation("File uploaded successfully to SeaweedFS. FID: {Fid}, FileName: {FileName}",
                assignResponse.Fid, fileName);

            return assignResponse.Fid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file to SeaweedFS: {FileName}", fileName);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<Stream> DownloadAsync(
        string fileReference,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var downloadUrl = $"{_options.VolumeUrl}/{fileReference}";
            var response = await _httpClient.GetAsync(downloadUrl, cancellationToken);
            response.EnsureSuccessStatusCode();

            var memoryStream = new MemoryStream();
            await response.Content.CopyToAsync(memoryStream, cancellationToken);
            memoryStream.Position = 0;

            _logger.LogInformation("File downloaded from SeaweedFS. FID: {Fid}", fileReference);
            return memoryStream;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading file from SeaweedFS: {FileReference}", fileReference);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task DeleteAsync(
        string fileReference,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var deleteUrl = $"{_options.VolumeUrl}/{fileReference}";
            var response = await _httpClient.DeleteAsync(deleteUrl, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("File deleted from SeaweedFS. FID: {Fid}", fileReference);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file from SeaweedFS: {FileReference}", fileReference);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<bool> ExistsAsync(
        string fileReference,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var checkUrl = $"{_options.VolumeUrl}/{fileReference}";
            var request = new HttpRequestMessage(HttpMethod.Head, checkUrl);
            var response = await _httpClient.SendAsync(request, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Respuesta del endpoint /dir/assign de SeaweedFS
    /// </summary>
    private class SeaweedAssignResponse
    {
        public string Fid { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string PublicUrl { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
