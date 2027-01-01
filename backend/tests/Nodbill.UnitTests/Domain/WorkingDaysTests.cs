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
    public void Weekends_are_skipped(string from, int days, string to) =>
        Assert.Equal(DateOnly.Parse(to, CultureInfo.InvariantCulture), WorkingDays.Add(DateOnly.Parse(from, CultureInfo.InvariantCulture), days));
}
