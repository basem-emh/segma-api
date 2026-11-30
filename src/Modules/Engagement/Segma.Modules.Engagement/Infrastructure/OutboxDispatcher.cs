using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Segma.Modules.Engagement.Application;
using Segma.SharedKernel;

namespace Segma.Modules.Engagement.Infrastructure;

/// <summary>
/// Sends outbox messages outside the request (standards §4: heavy work in background).
/// Safe with several API instances: rows are claimed with UPDLOCK + READPAST (SQL Server's SKIP LOCKED).
/// </summary>
internal sealed partial class OutboxDispatcher(IServiceScopeFactory scopes, TimeProvider time, ILogger<OutboxDispatcher> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, time);
        do
        {
            try { await DispatchBatchAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException) { LogBatchFailed(logger, ex); }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal async Task DispatchBatchAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EngagementDbContext>();
        var email = scope.ServiceProvider.GetRequiredService<IEmailSender>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<EngagementOptions>>().Value;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var batch = await db.OutboxMessages
            .FromSql($"""
                SELECT TOP (20) * FROM engagement.outbox_messages WITH (UPDLOCK, READPAST, ROWLOCK)
                WHERE processed_at IS NULL AND attempts < {options.OutboxMaxAttempts}
                ORDER BY occurred_at
                """)
            .ToListAsync(ct);

        foreach (var message in batch)
        {
            try
            {
                switch (message.Type)
                {
                    case ConfirmationEmail.MessageType:
                        var m = JsonSerializer.Deserialize<ConfirmationEmail>(message.Payload)!;
                        var link = $"{options.WebBaseUrl.TrimEnd('/')}/{m.Locale}/waitlist/confirm?token={Uri.EscapeDataString(m.Token)}";
                        await email.SendAsync(EmailTemplates.Confirmation(m.Email, m.FullName, m.Locale, link), ct);
                        break;
                    default:
                        LogUnknownType(logger, message.Type);
                        break;
                }
                message.MarkProcessed(time.GetUtcNow());
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                message.MarkFailed(ex.Message);
                LogMessageFailed(logger, ex, message.Id, message.Attempts);
            }
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox batch failed")]
    private static partial void LogBatchFailed(ILogger logger, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox message {Id} failed (attempt {Attempts})")]
    private static partial void LogMessageFailed(ILogger logger, Exception ex, Guid id, int attempts);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Unknown outbox message type {Type}")]
    private static partial void LogUnknownType(ILogger logger, string type);
}
