using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Segma.SharedKernel;

namespace Segma.Common.Infrastructure;

public sealed class TurnstileOptions
{
    public const string Section = "Turnstile";
    /// <summary>Empty = verification disabled (development only; startup refuses empty in Production).</summary>
    public string SecretKey { get; set; } = "";
}

internal sealed class TurnstileVerifier(HttpClient http, IOptions<TurnstileOptions> options) : ICaptchaVerifier
{
    public async Task<bool> VerifyAsync(string? token, string? remoteIp, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(options.Value.SecretKey)) return true;
        if (string.IsNullOrWhiteSpace(token)) return false;

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["secret"] = options.Value.SecretKey,
            ["response"] = token,
            ["remoteip"] = remoteIp ?? "",
        });
        using var res = await http.PostAsync(new Uri("https://challenges.cloudflare.com/turnstile/v0/siteverify"), content, ct);
        if (!res.IsSuccessStatusCode) return false;
        var body = await res.Content.ReadFromJsonAsync<SiteVerifyResponse>(ct);
        return body?.Success == true;
    }

    private sealed record SiteVerifyResponse([property: JsonPropertyName("success")] bool Success);
}
