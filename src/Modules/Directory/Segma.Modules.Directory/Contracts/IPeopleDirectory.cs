namespace Segma.Modules.Directory.Contracts;

/// <summary>
/// Public contract of the Directory module. Other modules talk to people ONLY through this
/// interface — never through Directory tables (standards §1 rules).
/// </summary>
public interface IPeopleDirectory
{
    /// <summary>Creates the person as a Lead, or updates name/phone/locale if the email already exists.</summary>
    Task<Guid> UpsertLeadAsync(UpsertLeadRequest request, CancellationToken ct);

    /// <summary>Read-only summaries for display (admin lists, exports).</summary>
    Task<IReadOnlyDictionary<Guid, PersonSummary>> GetSummariesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
}

public sealed record PersonSummary(Guid Id, string FullName, string Email, string? Phone);

public sealed record UpsertLeadRequest(string FullName, string Email, string? Phone, string Locale);
