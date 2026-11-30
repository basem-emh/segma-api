using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Segma.Common.Infrastructure.Http;
using Segma.Modules.Engagement.Application;
using Segma.Modules.Engagement.Domain;

namespace Segma.Modules.Engagement.Endpoints;

public static class WaitlistEndpoints
{
    public const string AdminPolicy = "Admin";
    public const string JoinRateLimit = "waitlist-join";
    public const string ConfirmRateLimit = "waitlist-confirm";

    public static IEndpointRouteBuilder MapWaitlistEndpoints(this IEndpointRouteBuilder v1)
    {
        var pub = v1.MapGroup("/waitlist").WithTags("Waitlist").AllowAnonymous();

        pub.MapPost("/", async Task<Results<Accepted<JoinWaitlistResponse>, ProblemHttpResult>> (
                JoinWaitlistRequest body, JoinWaitlistHandler handler, HttpContext http, CancellationToken ct) =>
            {
                var ctx = new RequestContext(http.Connection.RemoteIpAddress?.ToString(), http.Request.Headers.UserAgent.ToString());
                var result = await handler.HandleAsync(body, ctx, ct);
                if (!result.IsSuccess) return result.Error!.ToProblem();
                return TypedResults.Accepted((string?)null, result.Value!);
            })
            .AddEndpointFilter<ValidationFilter<JoinWaitlistRequest>>()
            .RequireRateLimiting(JoinRateLimit)
            .WithName("JoinWaitlist")
            .WithSummary("Register interest. Always 202 for valid input (no account enumeration); sends a confirmation email.")
            .ProducesValidationProblem();

        pub.MapPost("/confirm", async Task<Results<Ok<ConfirmWaitlistResponse>, ProblemHttpResult>> (
                ConfirmWaitlistRequest body, ConfirmWaitlistHandler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(body, ct);
                if (!result.IsSuccess) return result.Error!.ToProblem();
                return TypedResults.Ok(result.Value!);
            })
            .RequireRateLimiting(ConfirmRateLimit)
            .WithName("ConfirmWaitlist")
            .WithSummary("Double opt-in confirmation from the emailed link.");

        var admin = v1.MapGroup("/admin/waitlist").WithTags("Admin · Waitlist").RequireAuthorization(AdminPolicy);

        admin.MapGet("/", (UserType? type, WaitlistStatus? status, int? page, int? pageSize, AdminWaitlistQueries q, CancellationToken ct) =>
                q.ListAsync(new WaitlistQuery(type, status, page ?? 1, pageSize ?? 25), ct))
            .WithName("ListWaitlist");

        admin.MapGet("/stats", (AdminWaitlistQueries q, CancellationToken ct) => q.StatsAsync(ct))
            .WithName("WaitlistStats")
            .WithSummary("Counts by type and confirmation status — the Level 0 investor metric.");

        admin.MapGet("/export.csv", (UserType? type, WaitlistStatus? status, AdminWaitlistQueries q, HttpContext http, CancellationToken ct) =>
            {
                http.Response.Headers.ContentDisposition = $"attachment; filename=segma-waitlist-{DateTime.UtcNow:yyyyMMdd}.csv";
                return TypedResults.Stream(async stream =>
                {
                    await using var writer = new StreamWriter(stream);
                    await foreach (var line in q.ExportCsvAsync(new WaitlistQuery(type, status), ct))
                        await writer.WriteLineAsync(line.AsMemory(), ct);
                }, "text/csv; charset=utf-8");
            })
            .WithName("ExportWaitlistCsv");

        return v1;
    }
}
