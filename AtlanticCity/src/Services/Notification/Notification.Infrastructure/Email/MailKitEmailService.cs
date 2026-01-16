// ============================================================================
// MailKitEmailService.cs - Implementación con MailKit
// ============================================================================

using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Notification.Application.Interfaces;

namespace Notification.Infrastructure.Email;

public class SmtpOptions
{
    public const string SectionName = "Smtp";
    public string Host { get; set; } = "mailhog";
    public int Port { get; set; } = 1025;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public bool UseSsl { get; set; }
    public string FromEmail { get; set; } = "noreply@atlanticcity.com";
    public string FromName { get; set; } = "Atlantic City System";
}

public class MailKitEmailService : IEmailService
{
    private readonly SmtpOptions _options;
    private readonly ILogger<MailKitEmailService> _logger;

    public MailKitEmailService(IOptions<SmtpOptions> options, ILogger<MailKitEmailService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string body, bool isHtml = true, CancellationToken cancellationToken = default)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_options.FromName, _options.FromEmail));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;

        var bodyBuilder = new BodyBuilder();
        if (isHtml)
            bodyBuilder.HtmlBody = body;
        else
            bodyBuilder.TextBody = body;

        message.Body = bodyBuilder.ToMessageBody();

        try
        {
            using var client = new SmtpClient();
            
            var secureOption = _options.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None;
            await client.ConnectAsync(_options.Host, _options.Port, secureOption, cancellationToken);

            if (!string.IsNullOrEmpty(_options.Username))
            {
                await client.AuthenticateAsync(_options.Username, _options.Password, cancellationToken);
            }

            await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Email sent to {To}: {Subject}", to, subject);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending email to {To}", to);
            throw;
        }
    }

    public async Task SendBulkUploadCompletedAsync(
        string to, 
        string fileName, 
        int totalRecords, 
        int processedRecords, 
        int failedRecords, 
        CancellationToken cancellationToken = default)
    {
        var subject = $"✅ Carga masiva completada: {fileName}";
        var body = $@"
        <!DOCTYPE html>
        <html>
        <head>
            <style>
                body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                .header {{ background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 20px; border-radius: 8px 8px 0 0; }}
                .content {{ background: #f9f9f9; padding: 20px; border-radius: 0 0 8px 8px; }}
                .stats {{ display: flex; justify-content: space-around; margin: 20px 0; }}
                .stat {{ text-align: center; padding: 15px; background: white; border-radius: 8px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); }}
                .stat-value {{ font-size: 24px; font-weight: bold; color: #667eea; }}
                .success {{ color: #28a745; }}
                .failed {{ color: #dc3545; }}
            </style>
        </head>
        <body>
            <div class='container'>
                <div class='header'>
                    <h1>✅ Carga Masiva Completada</h1>
                </div>
                <div class='content'>
                    <p>Hola,</p>
                    <p>Tu archivo <strong>{fileName}</strong> ha sido procesado exitosamente.</p>
                    
                    <div class='stats'>
                        <div class='stat'>
                            <div class='stat-value'>{totalRecords}</div>
                            <div>Total</div>
                        </div>
                        <div class='stat'>
                            <div class='stat-value success'>{processedRecords}</div>
                            <div>Exitosos</div>
                        </div>
                        <div class='stat'>
                            <div class='stat-value failed'>{failedRecords}</div>
                            <div>Fallidos</div>
                        </div>
                    </div>
                    
                    <p>Puedes ver los detalles en el sistema.</p>
                    <p>Saludos,<br>Atlantic City System</p>
                </div>
            </div>
        </body>
        </html>";

        await SendAsync(to, subject, body, true, cancellationToken);
    }

    public async Task SendBulkUploadFailedAsync(
        string to, 
        string fileName, 
        string errorDetails, 
        CancellationToken cancellationToken = default)
    {
        var subject = $"❌ Error en carga masiva: {fileName}";
        var body = $@"
        <!DOCTYPE html>
        <html>
        <head>
            <style>
                body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                .header {{ background: #dc3545; color: white; padding: 20px; border-radius: 8px 8px 0 0; }}
                .content {{ background: #f9f9f9; padding: 20px; border-radius: 0 0 8px 8px; }}
                .error-box {{ background: #fff3cd; border: 1px solid #ffc107; padding: 15px; border-radius: 8px; margin: 20px 0; }}
            </style>
        </head>
        <body>
            <div class='container'>
                <div class='header'>
                    <h1>❌ Error en Carga Masiva</h1>
                </div>
                <div class='content'>
                    <p>Hola,</p>
                    <p>Hubo un error al procesar tu archivo <strong>{fileName}</strong>.</p>
                    
                    <div class='error-box'>
                        <strong>Detalles del error:</strong>
                        <p>{errorDetails}</p>
                    </div>
                    
                    <p>Por favor, verifica el archivo e intenta nuevamente.</p>
                    <p>Saludos,<br>Atlantic City System</p>
                </div>
            </div>
        </body>
        </html>";

        await SendAsync(to, subject, body, true, cancellationToken);
    }
}
