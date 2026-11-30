using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Segma.Modules.Directory.Contracts;
using Segma.Modules.Engagement.Domain;
using Segma.Modules.Engagement.Infrastructure;
using Segma.SharedKernel;

namespace Segma.Modules.Engagement.Application;

public sealed record JoinWaitlistRequest(
    UserType Type,
    string FullName,
    string Email,
    string? Phone,
    string? Organization,
    string? Specialization,
    string? JobTitle,
    string? StudyYear,
    IReadOnlyList<CompanyInterest>? Interests,
    bool Consent,
    string ConsentVersion,
    string Locale,
    string? TurnstileToken,
    string? Source);

public sealed record JoinWaitlistResponse(string Status);

/// <summary>Request metadata the handler needs but must not trust from the body.</summary>
public sealed record RequestContext(string? RemoteIp, string? UserAgent);

internal sealed class JoinWaitlistValidator : AbstractValidator<JoinWaitlistRequest>
{
    private static readonly string[] StudyYears = ["1", "2", "3", "4", "5", "postgrad"];

    public JoinWaitlistValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.FullName).NotEmpty().MinimumLength(2).MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.Phone).MaximumLength(32).Matches(@"^\+?[0-9\s\-()]{7,20}$").When(x => !string.IsNullOrWhiteSpace(x.Phone));
        RuleFor(x => x.Organization).MaximumLength(200);
        RuleFor(x => x.Specialization).MaximumLength(200);
        RuleFor(x => x.JobTitle).MaximumLength(150);
        RuleFor(x => x.Consent).Equal(true).WithErrorCode("consent_required");
        RuleFor(x => x.ConsentVersion).Must(v => ConsentTexts.Accepted.Contains(v)).WithErrorCode("consent_version_unknown");
        RuleFor(x => x.Locale).Must(l => l is "ar" or "en");
        RuleFor(x => x.Source).MaximumLength(100);

        // Per-type required fields — mirror of fieldsByType in segma-web.
        RuleFor(x => x.Organization).NotEmpty(); // every type names its university / employer / company / faculty
        RuleFor(x => x.Specialization).NotEmpty().When(x => x.Type is UserType.Student or UserType.Academic);
        RuleFor(x => x.JobTitle).NotEmpty().When(x => x.Type is UserType.Expert or UserType.Company or UserType.Faculty);
        RuleFor(x => x.StudyYear).NotEmpty().Must(y => StudyYears.Contains(y)).When(x => x.Type == UserType.Student);
        RuleFor(x => x.Interests).NotEmpty().When(x => x.Type == UserType.Company);
        RuleForEach(x => x.Interests).IsInEnum();
    }
}

internal sealed class JoinWaitlistHandler(
    EngagementDbContext db,
    IPeopleDirectory people,
    ICaptchaVerifier captcha,
    TimeProvider time)
{
    public async Task<Result<JoinWaitlistResponse>> HandleAsync(JoinWaitlistRequest req, RequestContext ctx, CancellationToken ct)
    {
        if (!await captcha.VerifyAsync(req.TurnstileToken, ctx.RemoteIp, ct))
            return new Error("waitlist.captcha_failed", "Captcha verification failed.");

        var now = time.GetUtcNow();
        var personId = await people.UpsertLeadAsync(new UpsertLeadRequest(req.FullName, req.Email, req.Phone, req.Locale), ct);

        var details = new WaitlistDetails(req.Type, req.Organization, req.Specialization, req.JobTitle, req.StudyYear,
            req.Interests ?? [], req.Locale, req.Source);

        var entry = await db.WaitlistEntries.SingleOrDefaultAsync(e => e.PersonId == personId, ct);
        string? token;
        if (entry is null)
        {
            (entry, token) = WaitlistEntry.Register(personId, details, now);
            db.WaitlistEntries.Add(entry);
        }
        else
        {
            token = entry.Update(details, now);
        }

        db.ConsentRecords.Add(ConsentRecord.Grant(personId, ConsentPurposes.WaitlistContact, req.ConsentVersion,
            req.Locale, now, HashIp(ctx.RemoteIp), ctx.UserAgent));

        if (token is not null)
        {
            var payload = JsonSerializer.Serialize(new ConfirmationEmail(req.Email.Trim(), req.FullName.Trim(), req.Locale, token));
            db.OutboxMessages.Add(OutboxMessage.Create(ConfirmationEmail.MessageType, payload, now));
        }

        await db.SaveChangesAsync(ct); // entry + consent + outbox in one transaction

        // Same answer whether the email is new, pending or already confirmed: no account enumeration.
        return new JoinWaitlistResponse("pending_confirmation");
    }

    private static string? HashIp(string? ip) =>
        ip is null ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ip)));
}

internal sealed record ConfirmationEmail(string Email, string FullName, string Locale, string Token)
{
    public const string MessageType = "waitlist.confirmation_email";
}
