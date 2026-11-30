using Segma.SharedKernel;

namespace Segma.Modules.Engagement.Domain;

/// <summary>
/// Immutable proof of consent (standards §9.3 / Egypt PDPL 151/2020): who agreed, to which text
/// version, when, in which language. Withdrawal sets WithdrawnAt; rows are never edited otherwise.
/// </summary>
public sealed class ConsentRecord : Entity
{
    private ConsentRecord() { } // EF

    public Guid PersonId { get; private set; }
    public string Purpose { get; private set; } = "";
    public string TextVersion { get; private set; } = "";
    public string Locale { get; private set; } = "";
    public DateTimeOffset GrantedAt { get; private set; }
    /// <summary>SHA-256 of the IP, not the IP itself (data minimisation).</summary>
    public string? IpHash { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTimeOffset? WithdrawnAt { get; private set; }

    public static ConsentRecord Grant(Guid personId, string purpose, string textVersion, string locale,
        DateTimeOffset now, string? ipHash, string? userAgent) => new()
    {
        PersonId = personId,
        Purpose = purpose,
        TextVersion = textVersion,
        Locale = locale,
        GrantedAt = now,
        IpHash = ipHash,
        UserAgent = userAgent is { Length: > 300 } ? userAgent[..300] : userAgent,
    };
}

public static class ConsentPurposes
{
    public const string WaitlistContact = "waitlist_contact";
}

/// <summary>Consent text versions the API accepts. Must match CONSENT_VERSION in segma-web.</summary>
public static class ConsentTexts
{
    public const string WaitlistV1 = "waitlist-v1";
    public static readonly IReadOnlySet<string> Accepted = new HashSet<string> { WaitlistV1 };
}
