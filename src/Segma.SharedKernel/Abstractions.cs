namespace Segma.SharedKernel;

/// <summary>Replaceable resources live behind interfaces (standards §1.1, §1 rules).</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct);
}

public sealed record EmailMessage(string To, string Subject, string HtmlBody, string TextBody);

public interface ICaptchaVerifier
{
    Task<bool> VerifyAsync(string? token, string? remoteIp, CancellationToken ct);
}

public interface ICurrentUser
{
    string? Id { get; }
}
