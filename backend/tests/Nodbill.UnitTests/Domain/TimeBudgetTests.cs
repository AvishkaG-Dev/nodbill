using Nodbill.Domain.Projects;

namespace Nodbill.UnitTests.Domain;

public class TimeBudgetTests
{
    [Theory]
    [InlineData(80, 0, TimeLevel.Ok, 80, 0)]
    [InlineData(80, 52, TimeLevel.Ok, 28, 0)]
    [InlineData(80, 59.99, TimeLevel.Ok, 20.01, 0)]
    [InlineData(80, 60, TimeLevel.Low, 20, 0)]
    [InlineData(80, 79.99, TimeLevel.Low, 0.01, 0)]
    [InlineData(80, 80, TimeLevel.Full, 0, 0)]
    [InlineData(80, 86.5, TimeLevel.Over, 0, 6.5)]
    public void The_warning_changes_at_the_limits(decimal planned, decimal used, TimeLevel level, decimal left, decimal over)
    {
        var budget = TimeBudget.Of(planned, used)!;
        Assert.Equal((level, left, over), (budget.Level, budget.Left, budget.Over));
    }

    [Fact]
    public void Without_agreed_hours_there_is_no_warning()
    {
        Assert.Null(TimeBudget.Of(null, 10));
        Assert.Null(TimeBudget.Of(0, 10));
        Assert.Null(TimeBudget.Of(80, null));
    }
}
