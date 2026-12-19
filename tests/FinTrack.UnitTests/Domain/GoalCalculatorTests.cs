using FinTrack.Domain.Calculations;
using FinTrack.Domain.Enums;

namespace FinTrack.UnitTests.Domain;

public class GoalCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    [Fact]
    public void Calculate_HalfWay_ReturnsPercentAndRemaining()
    {
        var progress = GoalCalculator.Calculate(50_000m, 100_000m, Today.AddDays(60), Today);

        Assert.Equal(50m, progress.Percent);
        Assert.Equal(50_000m, progress.Remaining);
        Assert.Equal(GoalStatus.InProgress, progress.Status);
    }

    [Fact]
    public void Calculate_TargetReached_IsAchievedWithZeroContribution()
    {
        var progress = GoalCalculator.Calculate(120_000m, 100_000m, Today.AddDays(60), Today);

        Assert.Equal(GoalStatus.Achieved, progress.Status);
        Assert.Equal(100m, progress.Percent);   // не больше 100
        Assert.Equal(0m, progress.Remaining);
        Assert.Equal(0m, progress.MonthlyContribution);
    }

    [Fact]
    public void Calculate_TargetReachedAfterDeadline_StaysAchieved()
    {
        var progress = GoalCalculator.Calculate(100_000m, 100_000m, Today.AddDays(-5), Today);

        Assert.Equal(GoalStatus.Achieved, progress.Status);
    }

    [Fact]
    public void Calculate_NegativeCurrent_PercentIsZeroAndRemainingExceedsTarget()
    {
        var progress = GoalCalculator.Calculate(-1_000m, 10_000m, Today.AddDays(30), Today);

        Assert.Equal(0m, progress.Percent);
        Assert.Equal(11_000m, progress.Remaining);
    }

    [Fact]
    public void Calculate_SixtyDaysLeft_SplitsRemainingIntoTwoContributions()
    {
        var progress = GoalCalculator.Calculate(40_000m, 100_000m, Today.AddDays(60), Today);

        Assert.Equal(30_000m, progress.MonthlyContribution);
    }

    [Fact]
    public void Calculate_ContributionIsRoundedUpToKopeck()
    {
        // осталось 100, 90 дней = 3 месяца: 33,333… → 33,34
        var progress = GoalCalculator.Calculate(0m, 100m, Today.AddDays(90), Today);

        Assert.Equal(33.34m, progress.MonthlyContribution);
    }

    [Fact]
    public void Calculate_DeadlineIsToday_ContributionIsWholeRemaining()
    {
        var progress = GoalCalculator.Calculate(0m, 5_000m, Today, Today);

        Assert.Equal(GoalStatus.InProgress, progress.Status);
        Assert.Equal(5_000m, progress.MonthlyContribution);
    }

    [Fact]
    public void Calculate_DeadlinePassed_IsOverdueWithoutContribution()
    {
        var progress = GoalCalculator.Calculate(1_000m, 5_000m, Today.AddDays(-1), Today);

        Assert.Equal(GoalStatus.Overdue, progress.Status);
        Assert.Null(progress.MonthlyContribution);
        Assert.Equal(4_000m, progress.Remaining);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(30, 1)]
    [InlineData(31, 2)]
    [InlineData(90, 3)]
    public void MonthsLeft_RoundsDaysUpToThirtyDayMonths(int days, int expected)
    {
        Assert.Equal(expected, GoalCalculator.MonthsLeft(Today, Today.AddDays(days)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Calculate_NonPositiveTarget_Throws(int target)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => GoalCalculator.Calculate(0m, target, Today.AddDays(30), Today));
    }
}