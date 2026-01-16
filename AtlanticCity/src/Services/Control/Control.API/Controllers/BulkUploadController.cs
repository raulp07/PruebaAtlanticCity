// ============================================================================
// BulkUploadController.cs - API Controller para cargas masivas
// Endpoints REST para subir archivos y consultar estado
// ============================================================================

using Control.Application.DTOs;
using Control.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Control.API.Controllers;

/// <summary>
/// Controller para operaciones de carga masiva.
/// Proporciona endpoints para subir archivos Excel y consultar el estado del procesamiento.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BulkUploadController : ControllerBase
{
    private readonly IBulkUploadService _bulkUploadService;
    private readonly ILogger<BulkUploadController> _logger;

    public BulkUploadController(
        IBulkUploadService bulkUploadService,
        ILogger<BulkUploadController> logger)
    {
        _bulkUploadService = bulkUploadService;
        _logger = logger;
    }

    /// <summary>
    /// Sube un archivo para procesamiento masivo
    /// </summary>
    /// <param name="file">Archivo Excel (.xlsx, .xls) o CSV</param>
    /// <returns>Información de la carga creada</returns>
    [HttpPost("upload")]
    [RequestSizeLimit(50 * 1024 * 1024)] // 50 MB máximo
    [ProducesResponseType(typeof(BulkUploadCreatedDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<BulkUploadCreatedDto>> Upload(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        // Validar archivo
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "No se proporcionó ningún archivo" });
        }

        // Validar extensión
        var allowedExtensions = new[] { ".xlsx", ".xls", ".csv" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension))
        {
            return BadRequest(new { message = "Formato de archivo no permitido. Use Excel (.xlsx, .xls) o CSV (.csv)" });
        }

        // Obtener ID del usuario autenticado
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized(new { message = "Usuario no identificado" });
        }

        try
        {
            var dto = new CreateBulkUploadDto
            {
                FileName = file.FileName,
                FileStream = file.OpenReadStream(),
                ContentType = file.ContentType
            };

            var result = await _bulkUploadService.CreateAsync(userId, dto, cancellationToken);

            _logger.LogInformation(
                "Bulk upload created. Id: {BulkUploadId}, User: {UserId}, File: {FileName}",
                result.Id, userId, file.FileName);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating bulk upload for user {UserId}", userId);
            return StatusCode(500, new { message = "Error interno al procesar la carga" });
        }
    }

    /// <summary>
    /// Obtiene una carga masiva por ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BulkUploadDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BulkUploadDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _bulkUploadService.GetByIdAsync(id, cancellationToken);
        if (result == null)
        {
            return NotFound(new { message = "Carga no encontrada" });
        }
        return Ok(result);
    }

    /// <summary>
    /// Obtiene el estado actual de procesamiento de una carga
    /// </summary>
    [HttpGet("{id:guid}/status")]
    [ProducesResponseType(typeof(BulkUploadStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BulkUploadStatusDto>> GetStatus(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _bulkUploadService.GetStatusAsync(id, cancellationToken);
        if (result == null)
        {
            return NotFound(new { message = "Carga no encontrada" });
        }
        return Ok(result);
    }

    /// <summary>
    /// Obtiene las cargas del usuario actual con paginación
    /// </summary>
    [HttpGet("my-uploads")]
    [ProducesResponseType(typeof(PagedBulkUploadsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedBulkUploadsDto>> GetMyUploads(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Unauthorized();
        }

        var result = await _bulkUploadService.GetUserUploadsAsync(
            userId, pageNumber, pageSize, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Obtiene los registros procesados de una carga
    /// </summary>
    [HttpGet("{id:guid}/records")]
    [ProducesResponseType(typeof(PagedUploadedRecordsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedUploadedRecordsDto>> GetRecords(
        Guid id,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] bool? onlyFailed = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _bulkUploadService.GetRecordsAsync(
            id, pageNumber, pageSize, onlyFailed, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Cancela una carga pendiente
    /// </summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var success = await _bulkUploadService.CancelAsync(id, cancellationToken);
        if (!success)
        {
            return BadRequest(new { message = "No se puede cancelar. La carga ya está en proceso o completada." });
        }
        return Ok(new { message = "Carga cancelada exitosamente" });
    }
}
