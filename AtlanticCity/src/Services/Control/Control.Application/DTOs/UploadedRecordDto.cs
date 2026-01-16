// ============================================================================
// UploadedRecordDto.cs - DTOs para registros procesados
// ============================================================================

namespace Control.Application.DTOs;

/// <summary>
/// DTO para representar un registro procesado
/// </summary>
public record UploadedRecordDto
{
    public Guid Id { get; init; }
    public Guid BulkUploadId { get; init; }
    public int RowNumber { get; init; }
    public string Data { get; init; } = string.Empty;
    public bool IsSuccess { get; init; }
    public string? ErrorMessage { get; init; }
    public DateTime ProcessedAt { get; init; }
}

/// <summary>
/// DTO para lista paginada de registros
/// </summary>
public record PagedUploadedRecordsDto
{
    public IEnumerable<UploadedRecordDto> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int PageNumber { get; init; }
    public int PageSize { get; init; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
