// ============================================================================
// NotificationController.cs - Controller de notificaciones
// ============================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Notification.Application.Interfaces;

namespace Notification.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificationController : ControllerBase
{
    private readonly IEmailService _emailService;
    private readonly ILogger<NotificationController> _logger;

    public NotificationController(IEmailService emailService, ILogger<NotificationController> logger)
    {
        _emailService = emailService;
        _logger = logger;
    }

    /// <summary>
    /// Envía un email de prueba
    /// </summary>
    [HttpPost("test-email")]
    [AllowAnonymous]
    public async Task<IActionResult> SendTestEmail([FromBody] TestEmailRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await _emailService.SendAsync(
                request.To,
                "Email de Prueba - Atlantic City",
                "<h1>Hola!</h1><p>Este es un email de prueba del sistema Atlantic City.</p>",
                true,
                cancellationToken);

            return Ok(new { message = "Email enviado exitosamente" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending test email");
            return StatusCode(500, new { message = "Error al enviar email" });
        }
    }

    /// <summary>
    /// Notifica que una carga masiva fue completada
    /// </summary>
    [HttpPost("bulk-upload-completed")]
    public async Task<IActionResult> NotifyBulkUploadCompleted(
        [FromBody] BulkUploadCompletedRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _emailService.SendBulkUploadCompletedAsync(
                request.Email,
                request.FileName,
                request.TotalRecords,
                request.ProcessedRecords,
                request.FailedRecords,
                cancellationToken);

            return Ok(new { message = "Notificación enviada" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending bulk upload completed notification");
            return StatusCode(500, new { message = "Error al enviar notificación" });
        }
    }

    /// <summary>
    /// Notifica que una carga masiva falló
    /// </summary>
    [HttpPost("bulk-upload-failed")]
    public async Task<IActionResult> NotifyBulkUploadFailed(
        [FromBody] BulkUploadFailedRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _emailService.SendBulkUploadFailedAsync(
                request.Email,
                request.FileName,
                request.ErrorDetails,
                cancellationToken);

            return Ok(new { message = "Notificación enviada" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending bulk upload failed notification");
            return StatusCode(500, new { message = "Error al enviar notificación" });
        }
    }
}

public record TestEmailRequest(string To);

public record BulkUploadCompletedRequest(
    string Email, 
    string FileName, 
    int TotalRecords, 
    int ProcessedRecords, 
    int FailedRecords);

public record BulkUploadFailedRequest(
    string Email, 
    string FileName, 
    string ErrorDetails);
