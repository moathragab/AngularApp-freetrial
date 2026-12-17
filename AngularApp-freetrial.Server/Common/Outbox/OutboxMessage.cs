using System.Text.Json;

namespace AngularApp_freetrial.Server.Common.Outbox;

public sealed class OutboxMessage
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private OutboxMessage() { }

    public Guid Id { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }
    public int RetryCount { get; private set; }
    public string? Error { get; private set; }

    public static OutboxMessage Create<T>(string type, T payload)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(type);

        return new OutboxMessage
        {
            Id = Guid.CreateVersion7(),
            Type = type.Trim(),
            Payload = JsonSerializer.Serialize(payload, JsonOptions),
            OccurredAtUtc = DateTimeOffset.UtcNow
        };
    }

    public void MarkProcessed()
    {
        ProcessedAtUtc = DateTimeOffset.UtcNow;
        Error = null;
    }

    public void MarkFailed(string error)
    {
        RetryCount++;
        Error = error.Length > 1000 ? error[..1000] : error;
    }
}
