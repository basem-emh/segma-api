using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Segma.Modules.Engagement.Domain;
using Segma.Modules.Engagement.Infrastructure;
using Segma.SharedKernel;
using Xunit;

namespace Segma.IntegrationTests;

public class WaitlistApiTests(SegmaApiFactory factory) : IClassFixture<SegmaApiFactory>
{
    private static object Student(string email) => new
    {
        type = "Student", fullName = "Mona Hassan", email, phone = "+20 100 000 0000",
        organization = "Beni-Suef University", specialization = "Geology", studyYear = "4",
        consent = true, consentVersion = "waitlist-v1", locale = "ar",
    };

    [Fact]
    public async Task Join_returns_202_saves_entry_consent_and_outbox_then_confirm_works()
    {
        var client = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@bsu.edu.eg";

        var res = await client.PostAsJsonAsync("/api/v1/waitlist", Student(email));
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EngagementDbContext>();
        var outbox = await db.OutboxMessages.OrderByDescending(o => o.OccurredAt).FirstAsync(o => o.Payload.Contains(email));
        var token = JsonDocument.Parse(outbox.Payload).RootElement.GetProperty("Token").GetString()!;
        Assert.True(await db.ConsentRecords.AnyAsync(c => c.Purpose == ConsentPurposes.WaitlistContact && c.TextVersion == "waitlist-v1"));

        var confirm = await client.PostAsJsonAsync("/api/v1/waitlist/confirm", new { token });
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        Assert.Contains("\"confirmed\"", await confirm.Content.ReadAsStringAsync());

        var again = await client.PostAsJsonAsync("/api/v1/waitlist/confirm", new { token });
        Assert.Contains("already_confirmed", await again.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Same_email_twice_keeps_one_entry_and_same_response()
    {
        var client = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@bsu.edu.eg";

        var a = await client.PostAsJsonAsync("/api/v1/waitlist", Student(email));
        var b = await client.PostAsJsonAsync("/api/v1/waitlist", Student(email.ToUpperInvariant()));

        Assert.Equal(HttpStatusCode.Accepted, a.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, b.StatusCode);
        Assert.Equal(await a.Content.ReadAsStringAsync(), await b.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Invalid_body_returns_validation_problem()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/waitlist", new { type = "Company", fullName = "x", email = "bad", consent = false, consentVersion = "waitlist-v1", locale = "en" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Unknown_token_returns_404()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/waitlist/confirm", new { token = "x".PadRight(43, 'x') });
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/admin/waitlist")]
    [InlineData("/api/v1/admin/waitlist/stats")]
    [InlineData("/api/v1/admin/waitlist/export.csv")]
    public async Task Admin_endpoints_require_login(string url)
    {
        var res = await factory.CreateClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Public_registration_of_admin_accounts_is_disabled()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/register", new { email = "x@y.z", password = "Password-123456" });
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Outbox_dispatch_sends_confirmation_email_with_link()
    {
        var client = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@bsu.edu.eg";
        await client.PostAsJsonAsync("/api/v1/waitlist", Student(email));

        var dispatcher = ActivatorUtilities.CreateInstance<OutboxDispatcher>(factory.Services);
        await dispatcher.DispatchBatchAsync(CancellationToken.None);

        await factory.Email.Received().SendAsync(
            Arg.Is<EmailMessage>(m => m.To == email && m.HtmlBody.Contains("/ar/waitlist/confirm?token=")),
            Arg.Any<CancellationToken>());
    }
}
