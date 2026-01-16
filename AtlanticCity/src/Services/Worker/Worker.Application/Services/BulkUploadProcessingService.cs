// ============================================================================
// BulkUploadProcessingService.cs - Servicio de procesamiento de archivos
// Lee archivos Excel y guarda registros en la base de datos
// ============================================================================

using System.Text.Json;
using ClosedXML.Excel;
using Control.Application.Events;
using Control.Application.Interfaces;
using Control.Domain.Entities;
using Control.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Worker.Application.Interfaces;

namespace Worker.Application.Services;

/// <summary>
/// Implementación del servicio de procesamiento de archivos.
/// Descarga el archivo de SeaweedFS, lee el Excel y guarda los registros.
/// </summary>
public class BulkUploadProcessingService : IBulkUploadProcessingService
{
    private readonly IBulkUploadRepository _bulkUploadRepository;
    private readonly IUploadedRecordRepository _uploadedRecordRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly IEventBus _eventBus;
    private readonly ILogger<BulkUploadProcessingService> _logger;

    // Tamaño del lote para inserción
    private const int BatchSize = 100;

    public BulkUploadProcessingService(
        IBulkUploadRepository bulkUploadRepository,
        IUploadedRecordRepository uploadedRecordRepository,
        IFileStorageService fileStorageService,
        IEventBus eventBus,
        ILogger<BulkUploadProcessingService> logger)
    {
        _bulkUploadRepository = bulkUploadRepository;
        _uploadedRecordRepository = uploadedRecordRepository;
        _fileStorageService = fileStorageService;
        _eventBus = eventBus;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task ProcessAsync(BulkUploadCreatedEvent @event, CancellationToken cancellationToken = default)
    {
        // 1. Obtener la entidad de carga
        var bulkUpload = await _bulkUploadRepository.GetByIdAsync(@event.BulkUploadId, cancellationToken);
        if (bulkUpload == null)
        {
            throw new InvalidOperationException($"BulkUpload not found: {@event.BulkUploadId}");
        }

        // 2. Descargar archivo de SeaweedFS
        _logger.LogInformation("Downloading file from SeaweedFS. FID: {FileReference}", @event.FileReference);
        using var fileStream = await _fileStorageService.DownloadAsync(@event.FileReference, cancellationToken);

        // 3. Leer el archivo
        List<Dictionary<string, object>> rows;
        try
        {
            rows = ReadFileData(fileStream, @event.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading file: {FileName}", @event.FileName);
            throw new InvalidOperationException($"Error al leer el archivo: {ex.Message}");
        }

        var totalRecords = rows.Count;
        _logger.LogInformation("File read successfully. Total rows: {TotalRows}", totalRecords);

        // 4. Marcar como en procesamiento
        bulkUpload.StartProcessing(totalRecords);
        await _bulkUploadRepository.UpdateAsync(bulkUpload, cancellationToken);

        // 5. Procesar filas en lotes
        var processedRecords = 0;
        var failedRecords = 0;
        var batch = new List<UploadedRecord>();

        for (int i = 0; i < rows.Count; i++)
        {
            try
            {
                var rowData = JsonSerializer.Serialize(rows[i]);

                // Validar la fila (aquí puedes agregar reglas de validación)
                var validationResult = ValidateRow(rows[i], i + 1);

                if (validationResult.IsValid)
                {
                    batch.Add(UploadedRecord.CreateSuccess(@event.BulkUploadId, i + 1, rowData));
                    processedRecords++;
                }
                else
                {
                    batch.Add(UploadedRecord.CreateFailed(@event.BulkUploadId, i + 1, rowData, validationResult.ErrorMessage!));
                    failedRecords++;
                }
            }
            catch (Exception ex)
            {
                batch.Add(UploadedRecord.CreateFailed(
                    @event.BulkUploadId,
                    i + 1,
                    "{}",
                    $"Error inesperado: {ex.Message}"));
                failedRecords++;
            }

            // Guardar lote cuando alcance el tamaño o sea el último
            if (batch.Count >= BatchSize || i == rows.Count - 1)
            {
                await _uploadedRecordRepository.AddRangeAsync(batch, cancellationToken);
                batch.Clear();

                // Actualizar progreso
                bulkUpload.UpdateProgress(processedRecords, failedRecords);
                await _bulkUploadRepository.UpdateAsync(bulkUpload, cancellationToken);

                // Publicar evento de progreso
                await _eventBus.PublishAsync(new BulkUploadProgressEvent
                {
                    BulkUploadId = @event.BulkUploadId,
                    TotalRecords = totalRecords,
                    ProcessedRecords = processedRecords,
                    FailedRecords = failedRecords,
                    ProgressPercentage = Math.Round((double)(processedRecords + failedRecords) / totalRecords * 100, 2)
                }, "bulk-upload.progress", cancellationToken);

                _logger.LogDebug(
                    "Progress: {Processed}/{Total} ({Percentage}%)",
                    processedRecords + failedRecords, totalRecords,
                    Math.Round((double)(processedRecords + failedRecords) / totalRecords * 100, 2));
            }
        }

        // 6. Marcar como completado
        bulkUpload.Complete();
        await _bulkUploadRepository.UpdateAsync(bulkUpload, cancellationToken);

        // 7. Publicar evento de completado (para notificación)
        await _eventBus.PublishAsync(new BulkUploadCompletedEvent
        {
            BulkUploadId = @event.BulkUploadId,
            UserId = @event.UserId,
            FileName = @event.FileName,
            TotalRecords = totalRecords,
            ProcessedRecords = processedRecords,
            FailedRecords = failedRecords
        }, "bulk-upload.completed", cancellationToken);

        _logger.LogInformation(
            "Bulk upload completed. Id: {BulkUploadId}, Processed: {Processed}, Failed: {Failed}",
            @event.BulkUploadId, processedRecords, failedRecords);
    }

    /// <inheritdoc/>
    public async Task MarkAsFailedAsync(Guid bulkUploadId, string errorMessage, CancellationToken cancellationToken = default)
    {
        var bulkUpload = await _bulkUploadRepository.GetByIdAsync(bulkUploadId, cancellationToken);
        if (bulkUpload != null)
        {
            bulkUpload.Fail(errorMessage);
            await _bulkUploadRepository.UpdateAsync(bulkUpload, cancellationToken);

            await _eventBus.PublishAsync(new BulkUploadFailedEvent
            {
                BulkUploadId = bulkUploadId,
                UserId = bulkUpload.UserId,
                FileName = bulkUpload.FileName,
                ErrorDetails = errorMessage
            }, "bulk-upload.failed", cancellationToken);
        }
    }

    /// <summary>
    /// Determina el método de lectura según la extensión
    /// </summary>
    private List<Dictionary<string, object>> ReadFileData(Stream fileStream, string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        if (extension == ".csv")
        {
            return ReadCsvFile(fileStream);
        }

        return ReadExcelFile(fileStream);
    }

    /// <summary>
    /// Lee un archivo CSV básico
    /// </summary>
    private List<Dictionary<string, object>> ReadCsvFile(Stream fileStream)
    {
        var rows = new List<Dictionary<string, object>>();
        using var reader = new StreamReader(fileStream);

        var headerLine = reader.ReadLine();
        if (string.IsNullOrWhiteSpace(headerLine)) return rows;

        var headers = headerLine.Split(',').Select(h => h.Trim()).ToList();

        while (!reader.EndOfStream)
        {
            var line = reader.ReadLine();
            if (string.IsNullOrWhiteSpace(line)) continue;

            var values = line.Split(',');
            var rowData = new Dictionary<string, object>();

            for (int i = 0; i < headers.Count; i++)
            {
                var value = i < values.Length ? values[i].Trim() : "";
                rowData[headers[i]] = value;
            }

            rows.Add(rowData);
        }

        return rows;
    }

    /// <summary>
    /// Lee un archivo Excel y retorna las filas como diccionarios
    /// </summary>
    private List<Dictionary<string, object>> ReadExcelFile(Stream fileStream)
    {
        var rows = new List<Dictionary<string, object>>();

        using var workbook = new XLWorkbook(fileStream);
        var worksheet = workbook.Worksheet(1);

        // Obtener encabezados de la primera fila
        var headerRow = worksheet.FirstRowUsed();
        var headers = new List<string>();

        foreach (var cell in headerRow.CellsUsed())
        {
            headers.Add(cell.GetString());
        }

        // Leer filas de datos
        var dataRows = worksheet.RowsUsed().Skip(1);
        foreach (var row in dataRows)
        {
            var rowData = new Dictionary<string, object>();

            for (int i = 0; i < headers.Count; i++)
            {
                var cell = row.Cell(i + 1);
                rowData[headers[i]] = cell.GetValue<object>();
            }

            rows.Add(rowData);
        }

        return rows;
    }

    /// <summary>
    /// Valida una fila de datos
    /// </summary>
    private (bool IsValid, string? ErrorMessage) ValidateRow(Dictionary<string, object> row, int rowNumber)
    {
        // Ejemplo de validaciones básicas
        // Puedes personalizar según las reglas de negocio

        // Validar que la fila no esté vacía
        if (row.Count == 0 || row.Values.All(v => v == null || string.IsNullOrWhiteSpace(v.ToString())))
        {
            return (false, $"Fila {rowNumber}: La fila está vacía");
        }

        // Aquí puedes agregar más validaciones según el formato esperado
        // Por ejemplo, validar campos obligatorios, formatos de fecha, etc.

        return (true, null);
    }
}
