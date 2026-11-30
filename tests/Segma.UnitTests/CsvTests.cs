using Segma.Modules.Engagement.Application;
using Xunit;

namespace Segma.UnitTests;

public class CsvTests
{
    [Theory]
    [InlineData("=HYPERLINK(\"x\")", "\"'=HYPERLINK(\"\"x\"\")\"")]
    [InlineData("@SUM(A1)", "\"'@SUM(A1)\"")]
    [InlineData("كلية علوم الأرض", "\"كلية علوم الأرض\"")]
    [InlineData(null, "")]
    public void Csv_quotes_and_neutralises_formulas(string? input, string expected) =>
        Assert.Equal(expected, AdminWaitlistQueries.Csv(input));
}
