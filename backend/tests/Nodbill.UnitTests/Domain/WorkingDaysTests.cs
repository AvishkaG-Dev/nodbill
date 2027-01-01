using System.Globalization;
using Nodbill.Domain.Projects;

namespace Nodbill.UnitTests.Domain;

public class WorkingDaysTests
{
    [Theory]
    [InlineData("2027-02-26", 1, "2027-03-01")] // Friday to Monday.
    [InlineData("2027-02-26", 0, "2027-02-26")]
    [InlineData("2027-02-22", 4, "2027-02-26")]
    [InlineData("2027-02-22", 10, "2027-03-08")]
    [InlineData("2027-02-27", 1, "2027-03-01")] // A due date on a Saturday.
    public void Weekends_are_skipped(string from, int days, string to) => Assert.Equal(Date(to), WorkingDays.Add(Date(from), days));

    [Theory]
    [InlineData("2027-02-12", "2027-02-26", 10)] // The dates of the release plan, before and after the approval.
    [InlineData("2027-02-12", "2027-03-01", 11)]
    [InlineData("2027-02-12", "2027-02-12", 0)]
    [InlineData("2027-02-12", "2027-02-14", 0)] // Only a weekend.
    [InlineData("2027-02-12", "2027-02-01", 0)]
    public void Working_days_left_are_counted(string today, string last, int expected) => Assert.Equal(expected, WorkingDays.Left(Date(today), Date(last)));

    private static DateOnly Date(string text) => DateOnly.Parse(text, CultureInfo.InvariantCulture);
}
