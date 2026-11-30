using Microsoft.EntityFrameworkCore;
using Segma.Modules.Engagement.Domain;
using Segma.Modules.Engagement.Infrastructure;
using Segma.SharedKernel;

namespace Segma.Modules.Engagement.Application;

public sealed record ConfirmWaitlistRequest(string Token);
public sealed record ConfirmWaitlistResponse(string Status);

internal sealed class ConfirmWaitlistHandler(EngagementDbContext db, TimeProvider time)
{
    public async Task<Result<ConfirmWaitlistResponse>> HandleAsync(ConfirmWaitlistRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Token) || req.Token.Length > 200)
            return new Error("waitlist.token_invalid", "Invalid confirmation link.", ErrorKind.NotFound);

        var hash = WaitlistEntry.HashToken(req.Token);
        var entry = await db.WaitlistEntries.SingleOrDefaultAsync(e => e.ConfirmationTokenHash == hash, ct);
        if (entry is null)
            return new Error("waitlist.token_invalid", "Invalid confirmation link.", ErrorKind.NotFound);

        var result = entry.Confirm(req.Token, time.GetUtcNow());
        if (!result.IsSuccess) return result.Error!;

        await db.SaveChangesAsync(ct);
        return new ConfirmWaitlistResponse(result.Value ? "already_confirmed" : "confirmed");
    }
}
