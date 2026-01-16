// ============================================================================
// IEmailService.cs - Interfaz del servicio de Email
// ============================================================================

namespace Notification.Application.Interfaces;

public interface IEmailService
{
    Task SendAsync(string to, string subject, string body, bool isHtml = true, CancellationToken cancellationToken = default);
    Task SendBulkUploadCompletedAsync(string to, string fileName, int totalRecords, int processedRecords, int failedRecords, CancellationToken cancellationToken = default);
    Task SendBulkUploadFailedAsync(string to, string fileName, string errorDetails, CancellationToken cancellationToken = default);
}
