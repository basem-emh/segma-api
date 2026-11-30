using Segma.SharedKernel;

namespace Segma.Modules.Directory.Domain;

/// <summary>
/// A human being in the SEGMA ecosystem. Roles (student, professor, expert…) are NOT stored here:
/// from Level 1 they become Memberships linking a Person to an Organization, so a career history
/// never needs a migration.
/// </summary>
public sealed class Person : AuditableEntity
{
    private Person() { } // EF

    public string FullName { get; private set; } = "";
    /// <summary>Stored lower-cased and trimmed; unique.</summary>
    public string Email { get; private set; } = "";
    public string? Phone { get; private set; }
    public string PreferredLocale { get; private set; } = "ar";
    /// <summary>ISO 3166-1 alpha-2. Null until known — the platform is multi-country from day one.</summary>
    public string? CountryCode { get; private set; }
    public PersonStatus Status { get; private set; } = PersonStatus.Lead;

    public static Person CreateLead(string fullName, string email, string? phone, string locale) => new()
    {
        FullName = fullName.Trim(),
        Email = NormalizeEmail(email),
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
        PreferredLocale = locale,
    };

    public void UpdateContact(string fullName, string? phone, string locale)
    {
        FullName = fullName.Trim();
        if (!string.IsNullOrWhiteSpace(phone)) Phone = phone.Trim();
        PreferredLocale = locale;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}

/// <summary>Stored as string (standards §6: enums stored stably).</summary>
public enum PersonStatus
{
    Lead,
    Contact,
    Guest,
}
