using Segma.Modules.Engagement.Application;
using Segma.Modules.Engagement.Domain;
using Xunit;

namespace Segma.UnitTests;

public class JoinWaitlistValidatorTests
{
    private readonly JoinWaitlistValidator _validator = new();

    private static JoinWaitlistRequest Valid(UserType type = UserType.Student) => new(
        type, "Mona Hassan", "mona@bsu.edu.eg", "+20 100 000 0000",
        "Beni-Suef University", "Geology", type is UserType.Student or UserType.Academic ? null : "Manager",
        type == UserType.Student ? "4" : null,
        type == UserType.Company ? [CompanyInterest.Sponsorship] : null,
        true, ConsentTexts.WaitlistV1, "ar", null, null);

    [Theory]
    [InlineData(UserType.Student)]
    [InlineData(UserType.Academic)]
    [InlineData(UserType.Expert)]
    [InlineData(UserType.Company)]
    [InlineData(UserType.Faculty)]
    public void Valid_request_passes_for_every_type(UserType type) =>
        Assert.True(_validator.Validate(Valid(type)).IsValid);

    [Fact]
    public void Consent_is_required() =>
        Assert.False(_validator.Validate(Valid() with { Consent = false }).IsValid);

    [Fact]
    public void Unknown_consent_version_is_rejected() =>
        Assert.False(_validator.Validate(Valid() with { ConsentVersion = "v0" }).IsValid);

    [Fact]
    public void Company_needs_at_least_one_interest() =>
        Assert.False(_validator.Validate(Valid(UserType.Company) with { Interests = [] }).IsValid);

    [Fact]
    public void Student_needs_a_known_study_year() =>
        Assert.False(_validator.Validate(Valid() with { StudyYear = "9" }).IsValid);

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    public void Email_must_be_valid(string email) =>
        Assert.False(_validator.Validate(Valid() with { Email = email }).IsValid);

    [Fact]
    public void Locale_must_be_ar_or_en() =>
        Assert.False(_validator.Validate(Valid() with { Locale = "fr" }).IsValid);
}
