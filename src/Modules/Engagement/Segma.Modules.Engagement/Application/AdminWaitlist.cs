using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Segma.Modules.Directory.Contracts;
using Segma.Modules.Engagement.Domain;
using Segma.Modules.Engagement.Infrastructure;

namespace Segma.Modules.Engagement.Application;

public sealed record WaitlistQuery(UserType? Type, WaitlistStatus? Status, int Page = 1, int PageSize = 25);

public sealed record WaitlistItem(
    Guid Id, UserType Type, WaitlistStatus Status, string FullName, string Email, string? Phone,
    string? Organization, string? Specialization, string? JobTitle, string? StudyYear,
    IReadOnlyList<CompanyInterest> Interests, string Locale, string? Source, DateTimeOffset CreatedAt, DateTimeOffset? ConfirmedAt);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

/// <summary>The numbers shown to the investor: registrations by type, confirmed vs pending.</summary>
public sealed record WaitlistStats(int Total, int Confirmed, IReadOnlyList<TypeCount> ByType, IReadOnlyList<InterestCount> CompanyInterests);
public sealed record TypeCount(UserType Type, int Total, int Confirmed);
public sealed record InterestCount(CompanyInterest Interest, int Companies);

internal sealed class AdminWaitlistQueries(EngagementDbContext db, IPeopleDirectory people)
{
    public const int MaxPageSize = 100;

    public async Task<PagedResult<WaitlistItem>> ListAsync(WaitlistQuery q, CancellationToken ct)
    {
        var page = Math.Max(1, q.Page);
        var size = Math.Clamp(q.PageSize, 1, MaxPageSize);
        var query = Filter(q);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(e => e.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new PagedResult<WaitlistItem>(await ToItems(rows, ct), page, size, total);
    }

    public async Task<WaitlistStats> StatsAsync(CancellationToken ct)
    {
        var byType = await db.WaitlistEntries.AsNoTracking()
            .GroupBy(e => e.Type)
            .Select(g => new TypeCount(g.Key, g.Count(), g.Count(e => e.Status == WaitlistStatus.Confirmed)))
            .ToListAsync(ct);

        var interests = await db.WaitlistEntries.AsNoTracking()
            .Where(e => e.Type == UserType.Company)
            .Select(e => e.Interests)
            .ToListAsync(ct);
        var interestCounts = Enum.GetValues<CompanyInterest>()
            .Select(i => new InterestCount(i, interests.Count(list => list.Contains(i))))
            .ToList();

        return new WaitlistStats(byType.Sum(t => t.Total), byType.Sum(t => t.Confirmed), byType, interestCounts);
    }

    /// <summary>CSV export, streamed in batches so it never loads the whole table (standards §1.1 data scaling).</summary>
    public async IAsyncEnumerable<string> ExportCsvAsync(WaitlistQuery q, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        yield return "﻿created_at,type,status,full_name,email,phone,organization,specialization,job_title,study_year,interests,locale,source,confirmed_at";
        const int batch = 500;
        for (var skip = 0; ; skip += batch)
        {
            var rows = await Filter(q).OrderBy(e => e.CreatedAt).Skip(skip).Take(batch).ToListAsync(ct);
            if (rows.Count == 0) yield break;
            foreach (var i in await ToItems(rows, ct))
            {
                yield return string.Join(',', Csv(i.CreatedAt.ToString("u", CultureInfo.InvariantCulture)), Csv(i.Type.ToString()),
                    Csv(i.Status.ToString()), Csv(i.FullName), Csv(i.Email), Csv(i.Phone), Csv(i.Organization), Csv(i.Specialization),
                    Csv(i.JobTitle), Csv(i.StudyYear), Csv(string.Join('|', i.Interests)), Csv(i.Locale), Csv(i.Source),
                    Csv(i.ConfirmedAt?.ToString("u", CultureInfo.InvariantCulture)));
            }
        }
    }

    private IQueryable<WaitlistEntry> Filter(WaitlistQuery q)
    {
        var query = db.WaitlistEntries.AsNoTracking();
        if (q.Type is { } t) query = query.Where(e => e.Type == t);
        if (q.Status is { } s) query = query.Where(e => e.Status == s);
        return query;
    }

    private async Task<IReadOnlyList<WaitlistItem>> ToItems(List<WaitlistEntry> rows, CancellationToken ct)
    {
        var persons = await people.GetSummariesAsync(rows.Select(r => r.PersonId).ToList(), ct);
        return rows.Select(e =>
        {
            persons.TryGetValue(e.PersonId, out var p);
            return new WaitlistItem(e.Id, e.Type, e.Status, p?.FullName ?? "", p?.Email ?? "", p?.Phone,
                e.OrganizationName, e.Specialization, e.JobTitle, e.StudyYear, e.Interests, e.Locale, e.Source, e.CreatedAt, e.ConfirmedAt);
        }).ToList();
    }

    /// <summary>Quotes values and neutralises spreadsheet formula injection (=, +, -, @).</summary>
    internal static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var v = value;
        if (v[0] is '=' or '+' or '-' or '@' or '\t' or '\r') v = "'" + v;
        var sb = new StringBuilder(v.Length + 2).Append('"').Append(v.Replace("\"", "\"\"", StringComparison.Ordinal)).Append('"');
        return sb.ToString();
    }
}
