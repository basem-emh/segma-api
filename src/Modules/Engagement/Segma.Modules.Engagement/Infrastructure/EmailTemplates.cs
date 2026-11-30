using System.Net;
using Segma.SharedKernel;

namespace Segma.Modules.Engagement.Infrastructure;

/// <summary>Bilingual transactional emails. Text kept here (not in DB) until the admin dashboard exists.</summary>
internal static class EmailTemplates
{
    public static EmailMessage Confirmation(string to, string fullName, string locale, string link)
    {
        var name = WebUtility.HtmlEncode(fullName);
        var safeLink = WebUtility.HtmlEncode(link);
        return locale == "en"
            ? new EmailMessage(to,
                "Confirm your place on the SEGMA waitlist",
                Html("ltr", $"Hi {name},", "Thanks for registering your interest in SEGMA. Confirm your email to reserve your place:", safeLink, "Confirm my registration", "This link expires in 7 days. If you didn't sign up, ignore this email."),
                $"Hi {fullName},\n\nConfirm your place on the SEGMA waitlist:\n{link}\n\nThis link expires in 7 days.")
            : new EmailMessage(to,
                "أكّد مكانك في قائمة انتظار سيجما",
                Html("rtl", $"أهلاً {name}،", "شكرًا لتسجيل اهتمامك بسيجما. أكّد بريدك الإلكتروني لحجز مكانك:", safeLink, "تأكيد التسجيل", "صلاحية الرابط 7 أيام. إذا لم تسجّل أنت، تجاهل هذه الرسالة."),
                $"أهلاً {fullName}،\n\nأكّد مكانك في قائمة انتظار سيجما:\n{link}\n\nصلاحية الرابط 7 أيام.");
    }

    private static string Html(string dir, string greeting, string body, string link, string cta, string footer) => $"""
        <!doctype html>
        <html dir="{dir}"><body style="margin:0;background:#07090c;font-family:Arial,sans-serif;color:#f2f4f7">
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0"><tr><td align="center" style="padding:40px 16px">
          <table role="presentation" width="520" style="max-width:520px;background:#0e1217;border:1px solid #2a313c;border-radius:16px">
            <tr><td style="padding:32px">
              <p style="margin:0 0 24px;font-size:14px;letter-spacing:6px;color:#f2f4f7">SEGMA <span style="color:#c9a86a;letter-spacing:0">سيجما</span></p>
              <p style="margin:0 0 12px;font-size:18px">{greeting}</p>
              <p style="margin:0 0 24px;font-size:15px;line-height:1.7;color:#a3acb9">{body}</p>
              <a href="{link}" style="display:inline-block;background:#c9a86a;color:#07090c;text-decoration:none;font-weight:bold;padding:14px 24px;border-radius:10px">{cta}</a>
              <p style="margin:24px 0 0;font-size:12px;color:#7a8391">{footer}</p>
            </td></tr>
          </table>
        </td></tr></table>
        </body></html>
        """;
}
