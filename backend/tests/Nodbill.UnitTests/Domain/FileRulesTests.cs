using Nodbill.Contracts.Quotes;
using Nodbill.Contracts.Requests;
using Nodbill.Contracts.Tasks;
using Nodbill.Contracts.Time;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Quotes;
using Nodbill.Domain.Requests;

namespace Nodbill.UnitTests.Domain;

public class FileRulesTests
{
    [Theory]
    [InlineData("brief.pdf", "application/pdf")]
    [InlineData("PHOTO.JPG", "image/jpeg")]
    [InlineData("page.html", null)]
    [InlineData("logo.svg", null)]
    [InlineData("setup.exe", null)]
    [InlineData("invoice.pdf.exe", null)]
    [InlineData("no-ending", null)]
    [InlineData("", null)]
    public void The_name_decides_the_type(string name, string? type) => Assert.Equal(type, FileRules.ContentType(name));

    [Theory]
    [InlineData("../../secret/brief.pdf", "brief.pdf")]
    [InlineData("C:\\Users\\me\\brief.pdf", "brief.pdf")]
    [InlineData("  brief\r\nX-Header: 1.pdf ", "briefX-Header: 1.pdf")]
    [InlineData("brief\u202Efdp.exe", "brieffdp.exe")]
    [InlineData(null, "")]
    public void A_name_loses_folders_and_hidden_characters(string? name, string clean) => Assert.Equal(clean, FileRules.CleanName(name));

    [Fact]
    public void A_long_name_keeps_its_ending()
    {
        var clean = FileRules.CleanName(new string('a', 300) + ".pdf");
        Assert.Equal(200, clean.Length);
        Assert.EndsWith("a.pdf", clean);
    }

    [Fact]
    public void Names_match_the_contract()
    {
        Assert.Equal(Enum.GetNames<RequestStatus>(), Enum.GetNames<RequestState>());
        Assert.Equal(Enum.GetNames<TaskState>(), Enum.GetNames<TaskStep>());
        Assert.Equal(Enum.GetNames<TimeLevel>(), Enum.GetNames<HoursLevel>());
        Assert.Equal(Enum.GetNames<DecisionOutcome>(), Enum.GetNames<DecisionKind>());
        Assert.Equal(Enum.GetNames<RequestSource>(), Enum.GetNames<RequestOrigin>());
    }

    [Theory, InlineData("40", true), InlineData("40.50", true), InlineData("40.501", false), InlineData("-1", false), InlineData("0", true), InlineData("99999999.99", true), InlineData("100000000", false)]
    public void Amounts_have_two_decimals(string value, bool valid) =>
        Assert.Equal(valid, Money.IsAmount(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));
}
