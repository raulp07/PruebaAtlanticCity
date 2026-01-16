// ============================================================================
// BulkUploadRepository.cs - Implementación del repositorio
// Operaciones de persistencia con EF Core
// ============================================================================

using Control.Domain.Entities;
using Control.Domain.Interfaces;
using Control.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Control.Infrastructure.Repositories;

/// <summary>
/// Implementación del repositorio de BulkUpload usando EF Core.
/// </summary>
public class BulkUploadRepository : IBulkUploadRepository
{
    private readonly ControlDbContext _context;

    public BulkUploadRepository(ControlDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc/>
    public async Task<BulkUpload?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.BulkUploads
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<BulkUpload>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.BulkUploads
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<BulkUpload> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Guid? userId = null,
        BulkUploadStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.BulkUploads.AsNoTracking();

        // Aplicar filtros
        if (userId.HasValue)
            query = query.Where(x => x.UserId == userId.Value);

        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        // Contar total
        var totalCount = await query.CountAsync(cancellationToken);

        // Paginar
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    /// <inheritdoc/>
    public async Task<BulkUpload> AddAsync(BulkUpload bulkUpload, CancellationToken cancellationToken = default)
    {
        await _context.BulkUploads.AddAsync(bulkUpload, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return bulkUpload;
    }

    /// <inheritdoc/>
    public async Task UpdateAsync(BulkUpload bulkUpload, CancellationToken cancellationToken = default)
    {
        _context.BulkUploads.Update(bulkUpload);
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.BulkUploads.FindAsync([id], cancellationToken);
        if (entity != null)
        {
            _context.BulkUploads.Remove(entity);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
