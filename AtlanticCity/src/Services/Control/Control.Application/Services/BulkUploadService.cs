// ============================================================================
// BulkUploadService.cs - Implementación del servicio de aplicación
// Orquesta la lógica de negocio para cargas masivas
// ============================================================================

using Control.Application.DTOs;
using Control.Application.Events;
using Control.Application.Interfaces;
using Control.Domain.Entities;
using Control.Domain.Interfaces;

namespace Control.Application.Services;

/// <summary>
/// Implementación del servicio de aplicación para cargas masivas.
/// Coordina repositorios, storage y mensajería para ejecutar los casos de uso.
/// </summary>
public class BulkUploadService : IBulkUploadService
{
    private readonly IBulkUploadRepository _bulkUploadRepository;
    private readonly IUploadedRecordRepository _uploadedRecordRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly IEventBus _eventBus;

    public BulkUploadService(
        IBulkUploadRepository bulkUploadRepository,
        IUploadedRecordRepository uploadedRecordRepository,
        IFileStorageService fileStorageService,
        IEventBus eventBus)
    {
        _bulkUploadRepository = bulkUploadRepository;
        _uploadedRecordRepository = uploadedRecordRepository;
        _fileStorageService = fileStorageService;
        _eventBus = eventBus;
    }

    /// <inheritdoc/>
    public async Task<BulkUploadCreatedDto> CreateAsync(
        Guid userId,
        CreateBulkUploadDto dto,
        CancellationToken cancellationToken = default)
    {
        // 1. Subir archivo a SeaweedFS
        var fileReference = await _fileStorageService.UploadAsync(
            dto.FileStream,
            dto.FileName,
            dto.ContentType,
            cancellationToken);

        // 2. Crear entidad de carga masiva
        var bulkUpload = BulkUpload.Create(userId, dto.FileName, fileReference);
        await _bulkUploadRepository.AddAsync(bulkUpload, cancellationToken);

        // 3. Publicar evento para que el Worker procese el archivo
        var @event = new BulkUploadCreatedEvent
        {
            BulkUploadId = bulkUpload.Id,
            UserId = userId,
            FileName = dto.FileName,
            FileReference = fileReference
        };
        
        await _eventBus.PublishWithRetryAsync(@event, "bulk-upload.created", cancellationToken: cancellationToken);

        return new BulkUploadCreatedDto
        {
            Id = bulkUpload.Id,
            Message = "Archivo recibido. El procesamiento iniciará en breve."
        };
    }

    /// <inheritdoc/>
    public async Task<BulkUploadDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var bulkUpload = await _bulkUploadRepository.GetByIdAsync(id, cancellationToken);
        return bulkUpload != null ? MapToDto(bulkUpload) : null;
    }

    /// <inheritdoc/>
    public async Task<BulkUploadStatusDto?> GetStatusAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var bulkUpload = await _bulkUploadRepository.GetByIdAsync(id, cancellationToken);
        if (bulkUpload == null) return null;

        var progressPercentage = bulkUpload.TotalRecords > 0
            ? Math.Round((double)(bulkUpload.ProcessedRecords + bulkUpload.FailedRecords) / bulkUpload.TotalRecords * 100, 2)
            : 0;

        return new BulkUploadStatusDto
        {
            Id = bulkUpload.Id,
            Status = bulkUpload.Status.ToString(),
            TotalRecords = bulkUpload.TotalRecords,
            ProcessedRecords = bulkUpload.ProcessedRecords,
            FailedRecords = bulkUpload.FailedRecords,
            ProgressPercentage = progressPercentage,
            IsComplete = bulkUpload.Status == BulkUploadStatus.Completed || 
                         bulkUpload.Status == BulkUploadStatus.Failed
        };
    }

    /// <inheritdoc/>
    public async Task<PagedBulkUploadsDto> GetUserUploadsAsync(
        Guid userId,
        int pageNumber = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _bulkUploadRepository.GetPagedAsync(
            pageNumber, pageSize, userId, null, cancellationToken);

        return new PagedBulkUploadsDto
        {
            Items = items.Select(MapToDto),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    /// <inheritdoc/>
    public async Task<PagedUploadedRecordsDto> GetRecordsAsync(
        Guid bulkUploadId,
        int pageNumber = 1,
        int pageSize = 50,
        bool? onlyFailed = null,
        CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _uploadedRecordRepository.GetPagedByBulkUploadIdAsync(
            bulkUploadId, pageNumber, pageSize, onlyFailed, cancellationToken);

        return new PagedUploadedRecordsDto
        {
            Items = items.Select(r => new UploadedRecordDto
            {
                Id = r.Id,
                BulkUploadId = r.BulkUploadId,
                RowNumber = r.RowNumber,
                Data = r.Data,
                IsSuccess = r.IsSuccess,
                ErrorMessage = r.ErrorMessage,
                ProcessedAt = r.ProcessedAt
            }),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    /// <inheritdoc/>
    public async Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var bulkUpload = await _bulkUploadRepository.GetByIdAsync(id, cancellationToken);
        if (bulkUpload == null) return false;

        // Solo se puede cancelar si está pendiente
        if (bulkUpload.Status != BulkUploadStatus.Pending)
            return false;

        bulkUpload.Fail("Cancelado por el usuario");
        await _bulkUploadRepository.UpdateAsync(bulkUpload, cancellationToken);
        return true;
    }

    /// <summary>
    /// Mapea entidad a DTO
    /// </summary>
    private static BulkUploadDto MapToDto(BulkUpload entity) => new()
    {
        Id = entity.Id,
        UserId = entity.UserId,
        FileName = entity.FileName,
        Status = entity.Status.ToString(),
        TotalRecords = entity.TotalRecords,
        ProcessedRecords = entity.ProcessedRecords,
        FailedRecords = entity.FailedRecords,
        ErrorDetails = entity.ErrorDetails,
        CreatedAt = entity.CreatedAt,
        UpdatedAt = entity.UpdatedAt
    };
}
