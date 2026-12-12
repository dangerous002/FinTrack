using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.UnitTests.Domain;

public class PeriodTests
{
    private static readonly DateOnly SomeDay = new(2026, 11, 20);

    [Fact]
    public void Containing_Month_StartsOnFirstDayAndEndsOnLast()
    {
        var period = Period.Containing(PeriodKind.Month, SomeDay);

        Assert.Equal(new DateOnly(2026, 11, 1), period.Start);
        Assert.Equal(new DateOnly(2026, 11, 30), period.End);
    }

    [Fact]
    public void Containing_Quarter_CoversThreeMonths()
    {
        var period = Period.Containing(PeriodKind.Quarter, SomeDay);

        Assert.Equal(new DateOnly(2026, 10, 1), period.Start);
        Assert.Equal(new DateOnly(2026, 12, 31), period.End);
    }

    [Fact]
    public void Containing_Year_CoversWholeYear()
    {
        var period = Period.Containing(PeriodKind.Year, SomeDay);

        Assert.Equal(new DateOnly(2026, 1, 1), period.Start);
        Assert.Equal(new DateOnly(2026, 12, 31), period.End);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 4)]
    [InlineData(6, 4)]
    [InlineData(7, 7)]
    [InlineData(9, 7)]
    [InlineData(10, 10)]
    [InlineData(12, 10)]
    public void Containing_Quarter_StartsOnFirstMonthOfQuarter(int month, int expectedStartMonth)
    {
        var period = Period.Containing(PeriodKind.Quarter, new DateOnly(2026, month, 15));

        Assert.Equal(new DateOnly(2026, expectedStartMonth, 1), period.Start);
    }

    [Theory]
    [InlineData(2026, 28)]
    [InlineData(2028, 29)] // високосный год
    public void End_OfFebruary_DependsOnLeapYear(int year, int lastDay)
    {
        var period = Period.Containing(PeriodKind.Month, new DateOnly(year, 2, 10));

        Assert.Equal(new DateOnly(year, 2, lastDay), period.End);
    }

    [Theory]
    [InlineData(PeriodKind.Month, 1)]
    [InlineData(PeriodKind.Quarter, 3)]
    [InlineData(PeriodKind.Year, 12)]
    public void Months_ReturnsLengthOfPeriod(PeriodKind kind, int expected)
    {
        Assert.Equal(expected, Period.Containing(kind, SomeDay).Months);
    }

    [Fact]
    public void Previous_Month_CrossesYearBoundary()
    {
        var january = Period.Containing(PeriodKind.Month, new DateOnly(2026, 1, 15));

        var previous = january.Previous();

        Assert.Equal(new DateOnly(2025, 12, 1), previous.Start);
        Assert.Equal(new DateOnly(2025, 12, 31), previous.End);
    }

    [Fact]
    public void Next_Quarter_CrossesYearBoundary()
    {
        var fourthQuarter = Period.Containing(PeriodKind.Quarter, new DateOnly(2026, 11, 20));

        var next = fourthQuarter.Next();

        Assert.Equal(new DateOnly(2027, 1, 1), next.Start);
        Assert.Equal(new DateOnly(2027, 3, 31), next.End);
    }

    [Fact]
    public void Previous_Year_GoesToPreviousYear()
    {
        var year = Period.Containing(PeriodKind.Year, SomeDay);

        Assert.Equal(new DateOnly(2025, 1, 1), year.Previous().Start);
    }

    [Fact]
    public void Shift_MovesByNumberOfPeriods()
    {
        var month = Period.Containing(PeriodKind.Month, SomeDay);

        Assert.Equal(new DateOnly(2026, 8, 1), month.Shift(-3).Start);
        Assert.Equal(new DateOnly(2027, 1, 1), month.Shift(2).Start);
    }

    [Fact]
    public void Contains_IncludesFirstAndLastDayOnly()
    {
        var period = Period.Containing(PeriodKind.Month, SomeDay);

        Assert.True(period.Contains(new DateOnly(2026, 11, 1)));
        Assert.True(period.Contains(new DateOnly(2026, 11, 30)));
        Assert.False(period.Contains(new DateOnly(2026, 10, 31)));
        Assert.False(period.Contains(new DateOnly(2026, 12, 1)));
    }

    [Fact]
    public void Equality_SamePeriodFromDifferentDates_IsEqual()
    {
        var first = Period.Containing(PeriodKind.Month, new DateOnly(2026, 11, 1));
        var second = Period.Containing(PeriodKind.Month, new DateOnly(2026, 11, 30));

        Assert.Equal(first, second);
    }
}