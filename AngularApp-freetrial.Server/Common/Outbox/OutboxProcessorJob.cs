using AngularApp_freetrial.Server.Data;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace AngularApp_freetrial.Server.Common.Outbox;

public sealed class OutboxProcessorJob(
    AppDbContext db,
    ILogger<OutboxProcessorJob> logger)
{
    private const int BatchSize = 20;

    [DisableConcurrentExecution(timeoutInSeconds: 60)]
    [AutomaticRetry(Attempts = 3)]
    public async Task ProcessPendingAsync(CancellationToken cancellationToken)
    {
        var pending = await db.OutboxMessages
            .Where(m => m.ProcessedAtUtc == null && m.RetryCount < 5)
            .OrderBy(m => m.OccurredAtUtc)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
        {
            return;
        }

        foreach (var message in pending)
        {
            try
            {
                // Simulates async work (sending email, generating invoice PDF, webhook dispatch)
                logger.LogInformation(
                    "Outbox processed message {MessageId} of type {MessageType} with payload {Payload}",
                    message.Id,
                    message.Type,
                    message.Payload);

                message.MarkProcessed();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed processing outbox message {MessageId}", message.Id);
                message.MarkFailed(ex.Message);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
