namespace Segma.Modules.Engagement.Domain;

/// <summary>
/// Saved in the same transaction as the business change; dispatched by OutboxDispatcher.
/// Guarantees "saved ⇒ email eventually sent" (and later: search indexing, AI pipelines).
/// </summary>
public sealed class OutboxMessage
{
    private OutboxMessage() { } // EF

    public Guid Id { get; private set; } = Guid.CreateVersion7();
    public string Type { get; private set; } = "";
    public string Payload { get; private set; } = "";
    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }

    public static OutboxMessage Create(string type, string payload, DateTimeOffset now) =>
        new() { Type = type, Payload = payload, OccurredAt = now };

    public void MarkProcessed(DateTimeOffset now) => ProcessedAt = now;

    public void MarkFailed(string error)
    {
        Attempts++;
        LastError = error.Length > 1000 ? error[..1000] : error;
    }
}
