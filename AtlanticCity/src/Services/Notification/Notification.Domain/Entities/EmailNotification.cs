// ============================================================================
// EmailNotification.cs - Entidad de notificación
// ============================================================================

namespace Notification.Domain.Entities;

public class EmailNotification
{
    public Guid Id { get; private set; }
    public string To { get; private set; } = string.Empty;
    public string Subject { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public bool IsHtml { get; private set; }
    public EmailStatus Status { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? SentAt { get; private set; }

    private EmailNotification() { }

    public static EmailNotification Create(string to, string subject, string body, bool isHtml = true)
    {
        return new EmailNotification
        {
            Id = Guid.NewGuid(),
            To = to,
            Subject = subject,
            Body = body,
            IsHtml = isHtml,
            Status = EmailStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void MarkAsSent()
    {
        Status = EmailStatus.Sent;
        SentAt = DateTime.UtcNow;
    }

    public void MarkAsFailed(string error)
    {
        Status = EmailStatus.Failed;
        ErrorMessage = error;
    }
}

public enum EmailStatus
{
    Pending = 0,
    Sent = 1,
    Failed = 2
}
