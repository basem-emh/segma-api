using System.Security.Cryptography;
using System.Text;
using Segma.SharedKernel;

namespace Segma.Modules.Engagement.Domain;

public enum UserType { Student, Academic, Expert, Company, Faculty }

public enum WaitlistStatus { PendingConfirmation, Confirmed }

public enum CompanyInterest { Sponsorship, Advertising, Talent, Partnership }

/// <summary>
/// One registration of interest per person. Organization is free text in Level 0; Level 1 adds a
/// nullable OrganizationId (additive change) once organizations exist in the Directory module.
/// </summary>
public sealed class WaitlistEntry : AuditableEntity
{
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromDays(7);

    private WaitlistEntry() { } // EF

    public Guid PersonId { get; private set; }
    public UserType Type { get; private set; }
    public string? OrganizationName { get; private set; }
    public string? Specialization { get; private set; }
    public string? JobTitle { get; private set; }
    public string? StudyYear { get; private set; }
    public List<CompanyInterest> Interests { get; private set; } = [];
    public string Locale { get; private set; } = "ar";
    public string? Source { get; private set; }
    public WaitlistStatus Status { get; private set; }
    public byte[]? ConfirmationTokenHash { get; private set; }
    public DateTimeOffset? TokenExpiresAt { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }

    public static (WaitlistEntry Entry, string Token) Register(Guid personId, WaitlistDetails d, DateTimeOffset now)
    {
        var entry = new WaitlistEntry { PersonId = personId, Status = WaitlistStatus.PendingConfirmation };
        entry.Apply(d);
        var token = entry.IssueToken(now);
        return (entry, token);
    }

    /// <summary>Re-registration with the same email: refresh details; re-issue a token only if still pending.</summary>
    public string? Update(WaitlistDetails d, DateTimeOffset now)
    {
        Apply(d);
        return Status == WaitlistStatus.PendingConfirmation ? IssueToken(now) : null;
    }

    /// <returns>true if it was already confirmed (link clicked twice), false if confirmed now.</returns>
    public Result<bool> Confirm(string token, DateTimeOffset now)
    {
        if (ConfirmationTokenHash is null || !CryptographicOperations.FixedTimeEquals(HashToken(token), ConfirmationTokenHash))
            return new Error("waitlist.token_invalid", "Invalid confirmation link.", ErrorKind.NotFound);
        if (Status == WaitlistStatus.Confirmed) return true;
        if (TokenExpiresAt is null || now > TokenExpiresAt)
            return new Error("waitlist.token_expired", "Confirmation link expired.", ErrorKind.Gone);

        Status = WaitlistStatus.Confirmed;
        ConfirmedAt = now;
        return false;
    }

    /// <summary>Tokens are never stored in clear: only their SHA-256 hash.</summary>
    public static byte[] HashToken(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));

    private string IssueToken(DateTimeOffset now)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        ConfirmationTokenHash = HashToken(token);
        TokenExpiresAt = now.Add(TokenLifetime);
        return token;
    }

    private void Apply(WaitlistDetails d)
    {
        Type = d.Type;
        OrganizationName = Clean(d.OrganizationName);
        Specialization = Clean(d.Specialization);
        JobTitle = Clean(d.JobTitle);
        StudyYear = d.Type == UserType.Student ? Clean(d.StudyYear) : null;
        Interests = d.Type == UserType.Company ? d.Interests.Distinct().ToList() : [];
        Locale = d.Locale;
        Source ??= Clean(d.Source); // keep the first attribution
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

public sealed record WaitlistDetails(
    UserType Type,
    string? OrganizationName,
    string? Specialization,
    string? JobTitle,
    string? StudyYear,
    IReadOnlyList<CompanyInterest> Interests,
    string Locale,
    string? Source);
