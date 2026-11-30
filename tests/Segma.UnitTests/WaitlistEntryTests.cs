using Segma.Modules.Engagement.Domain;
using Xunit;

namespace Segma.UnitTests;

public class WaitlistEntryTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 9, 0, 0, TimeSpan.Zero);

    private static WaitlistDetails Student() =>
        new(UserType.Student, "Beni-Suef University", "Geology", null, "4", [], "ar", "linkedin");

    [Fact]
    public void Register_issues_token_and_stores_only_its_hash()
    {
        var (entry, token) = WaitlistEntry.Register(Guid.NewGuid(), Student(), Now);

        Assert.Equal(WaitlistStatus.PendingConfirmation, entry.Status);
        Assert.True(token.Length >= 40);
        Assert.Equal(WaitlistEntry.HashToken(token), entry.ConfirmationTokenHash);
        Assert.Equal(Now + WaitlistEntry.TokenLifetime, entry.TokenExpiresAt);
    }

    [Fact]
    public void Confirm_with_valid_token_confirms_then_reports_already_confirmed()
    {
        var (entry, token) = WaitlistEntry.Register(Guid.NewGuid(), Student(), Now);

        var first = entry.Confirm(token, Now.AddHours(1));
        var second = entry.Confirm(token, Now.AddHours(2));

        Assert.True(first.IsSuccess);
        Assert.False(first.Value);
        Assert.Equal(WaitlistStatus.Confirmed, entry.Status);
        Assert.True(second.IsSuccess);
        Assert.True(second.Value);
    }

    [Fact]
    public void Confirm_after_expiry_fails_with_gone()
    {
        var (entry, token) = WaitlistEntry.Register(Guid.NewGuid(), Student(), Now);

        var result = entry.Confirm(token, Now + WaitlistEntry.TokenLifetime + TimeSpan.FromSeconds(1));

        Assert.False(result.IsSuccess);
        Assert.Equal("waitlist.token_expired", result.Error!.Code);
        Assert.Equal(WaitlistStatus.PendingConfirmation, entry.Status);
    }

    [Fact]
    public void Confirm_with_wrong_token_fails()
    {
        var (entry, _) = WaitlistEntry.Register(Guid.NewGuid(), Student(), Now);
        var result = entry.Confirm("not-the-token", Now);
        Assert.Equal("waitlist.token_invalid", result.Error!.Code);
    }

    [Fact]
    public void Update_when_confirmed_does_not_issue_new_token()
    {
        var (entry, token) = WaitlistEntry.Register(Guid.NewGuid(), Student(), Now);
        entry.Confirm(token, Now);

        var newToken = entry.Update(Student() with { Specialization = "Geophysics" }, Now.AddDays(1));

        Assert.Null(newToken);
        Assert.Equal("Geophysics", entry.Specialization);
    }

    [Fact]
    public void Non_company_types_never_keep_interests_and_non_students_never_keep_year()
    {
        var details = new WaitlistDetails(UserType.Expert, "Acme", null, "Geologist", "4", [CompanyInterest.Talent], "en", null);
        var (entry, _) = WaitlistEntry.Register(Guid.NewGuid(), details, Now);

        Assert.Empty(entry.Interests);
        Assert.Null(entry.StudyYear);
    }

    [Fact]
    public void Source_keeps_first_attribution()
    {
        var (entry, _) = WaitlistEntry.Register(Guid.NewGuid(), Student(), Now);
        entry.Update(Student() with { Source = "facebook" }, Now);
        Assert.Equal("linkedin", entry.Source);
    }
}
