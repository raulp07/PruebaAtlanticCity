// ============================================================================
// BulkUploadDto.cs - DTOs para transferencia de datos de cargas masivas
// Contiene los objetos de transferencia para la capa de presentación
// ============================================================================

namespace Control.Application.DTOs;

/// <summary>
/// DTO para representar una carga masiva en respuestas
/// </summary>
public record BulkUploadDto
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int TotalRecords { get; init; }
    public int ProcessedRecords { get; init; }
    public int FailedRecords { get; init; }
    public string? ErrorDetails { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    
    /// <summary>
    /// Porcentaje de progreso calculado
    /// </summary>
    public double ProgressPercentage => TotalRecords > 0 
        ? Math.Round((double)(ProcessedRecords + FailedRecords) / TotalRecords * 100, 2) 
        : 0;
}

/// <summary>
/// DTO para crear una nueva carga masiva
/// </summary>
public record CreateBulkUploadDto
{
    public required string FileName { get; init; }
    public required Stream FileStream { get; init; }
    public required string ContentType { get; init; }
}

/// <summary>
/// DTO para respuesta de creación de carga
/// </summary>
public record BulkUploadCreatedDto
{
    public Guid Id { get; init; }
    public string Message { get; init; } = string.Empty;
}

/// <summary>
/// DTO para lista paginada de cargas
/// </summary>
public record PagedBulkUploadsDto
{
    public IEnumerable<BulkUploadDto> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int PageNumber { get; init; }
    public int PageSize { get; init; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}

/// <summary>
/// DTO para consulta de estado de carga
/// </summary>
public record BulkUploadStatusDto
{
    public Guid Id { get; init; }
    public string Status { get; init; } = string.Empty;
    public int TotalRecords { get; init; }
    public int ProcessedRecords { get; init; }
    public int FailedRecords { get; init; }
    public double ProgressPercentage { get; init; }
    public bool IsComplete { get; init; }
}
