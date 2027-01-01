using System.Globalization;
using Nodbill.Domain.Quotes;

namespace Nodbill.UnitTests.Domain;

public class QuoteTests
{
    [Theory, InlineData("6", "40", "240.00"), InlineData("0.25", "42.50", "10.63"), InlineData("0.01", "0.50", "0.01"), InlineData("1.33", "99.99", "132.99")]
    public void The_total_is_hours_times_rate_to_the_cent(string hours, string rate, string total) =>
        Assert.Equal(D(total), Quote.TotalOf(D(hours), D(rate)));

    private static decimal D(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);
}
