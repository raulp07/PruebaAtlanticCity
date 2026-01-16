// ============================================================================
// ControlDbContext.cs - DbContext para Entity Framework Core
// Configuración de persistencia con PostgreSQL
// ============================================================================

using Control.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Control.Infrastructure.Persistence;

/// <summary>
/// DbContext para el servicio de Control.
/// Configura las entidades y relaciones con PostgreSQL.
/// </summary>
public class ControlDbContext : DbContext
{
    public ControlDbContext(DbContextOptions<ControlDbContext> options) : base(options)
    {
    }

    public DbSet<BulkUpload> BulkUploads => Set<BulkUpload>();
    public DbSet<UploadedRecord> UploadedRecords => Set<UploadedRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configuración de BulkUpload
        modelBuilder.Entity<BulkUpload>(entity =>
        {
            entity.ToTable("bulk_uploads");
            
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Id)
                .HasColumnName("id");
                
            entity.Property(e => e.UserId)
                .HasColumnName("user_id")
                .IsRequired();
                
            entity.Property(e => e.FileName)
                .HasColumnName("file_name")
                .HasMaxLength(255)
                .IsRequired();
                
            entity.Property(e => e.FileReference)
                .HasColumnName("file_reference")
                .HasMaxLength(500)
                .IsRequired();
                
            entity.Property(e => e.Status)
                .HasColumnName("status")
                .HasConversion<int>();
                
            entity.Property(e => e.TotalRecords)
                .HasColumnName("total_records");
                
            entity.Property(e => e.ProcessedRecords)
                .HasColumnName("processed_records");
                
            entity.Property(e => e.FailedRecords)
                .HasColumnName("failed_records");
                
            entity.Property(e => e.ErrorDetails)
                .HasColumnName("error_details")
                .HasMaxLength(4000);
                
            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at");
                
            entity.Property(e => e.UpdatedAt)
                .HasColumnName("updated_at");

            // Índices para consultas frecuentes
            entity.HasIndex(e => e.UserId).HasDatabaseName("ix_bulk_uploads_user_id");
            entity.HasIndex(e => e.Status).HasDatabaseName("ix_bulk_uploads_status");
            entity.HasIndex(e => e.CreatedAt).HasDatabaseName("ix_bulk_uploads_created_at");
        });

        // Configuración de UploadedRecord
        modelBuilder.Entity<UploadedRecord>(entity =>
        {
            entity.ToTable("uploaded_records");
            
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Id)
                .HasColumnName("id");
                
            entity.Property(e => e.BulkUploadId)
                .HasColumnName("bulk_upload_id")
                .IsRequired();
                
            entity.Property(e => e.RowNumber)
                .HasColumnName("row_number");
                
            entity.Property(e => e.Data)
                .HasColumnName("data")
                .HasColumnType("jsonb");
                
            entity.Property(e => e.IsSuccess)
                .HasColumnName("is_success");
                
            entity.Property(e => e.ErrorMessage)
                .HasColumnName("error_message")
                .HasMaxLength(1000);
                
            entity.Property(e => e.ProcessedAt)
                .HasColumnName("processed_at");

            // Relación con BulkUpload
            entity.HasOne(e => e.BulkUpload)
                .WithMany()
                .HasForeignKey(e => e.BulkUploadId)
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(e => e.BulkUploadId).HasDatabaseName("ix_uploaded_records_bulk_upload_id");
            entity.HasIndex(e => new { e.BulkUploadId, e.IsSuccess })
                .HasDatabaseName("ix_uploaded_records_bulk_upload_success");
        });
    }
}
