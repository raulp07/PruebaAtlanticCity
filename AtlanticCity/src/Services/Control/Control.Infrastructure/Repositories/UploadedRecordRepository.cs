// ============================================================================
// UploadedRecordRepository.cs - Repositorio de registros procesados
// Operaciones de persistencia optimizadas para bulk insert
// ============================================================================

using Control.Domain.Entities;
using Control.Domain.Interfaces;
using Control.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Control.Infrastructure.Repositories;

/// <summary>
/// Implementación del repositorio de UploadedRecord.
/// Optimizado para operaciones de inserción masiva.
/// </summary>
public class UploadedRecordRepository : IUploadedRecordRepository
{
    private readonly ControlDbContext _context;

    public UploadedRecordRepository(ControlDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<UploadedRecord>> GetByBulkUploadIdAsync(
        Guid bulkUploadId,
        CancellationToken cancellationToken = default)
    {
        return await _context.UploadedRecords
            .AsNoTracking()
            .Where(x => x.BulkUploadId == bulkUploadId)
            .OrderBy(x => x.RowNumber)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<UploadedRecord> Items, int TotalCount)> GetPagedByBulkUploadIdAsync(
        Guid bulkUploadId,
        int pageNumber,
        int pageSize,
        bool? onlyFailed = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.UploadedRecords
            .AsNoTracking()
            .Where(x => x.BulkUploadId == bulkUploadId);

        if (onlyFailed.HasValue)
            query = query.Where(x => x.IsSuccess != onlyFailed.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(x => x.RowNumber)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    /// <inheritdoc/>
    public async Task AddRangeAsync(
        IEnumerable<UploadedRecord> records,
        CancellationToken cancellationToken = default)
    {
        await _context.UploadedRecords.AddRangeAsync(records, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<int> CountSuccessAsync(Guid bulkUploadId, CancellationToken cancellationToken = default)
    {
        return await _context.UploadedRecords
            .CountAsync(x => x.BulkUploadId == bulkUploadId && x.IsSuccess, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<int> CountFailedAsync(Guid bulkUploadId, CancellationToken cancellationToken = default)
    {
        return await _context.UploadedRecords
            .CountAsync(x => x.BulkUploadId == bulkUploadId && !x.IsSuccess, cancellationToken);
    }
}
