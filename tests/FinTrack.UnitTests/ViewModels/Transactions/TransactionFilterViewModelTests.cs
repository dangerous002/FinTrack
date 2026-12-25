using FinTrack.Application.Dto;
using FinTrack.Domain.Enums;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class TransactionFilterViewModelTests
{
    private readonly TransactionFilterViewModel _filter = new();

    [Fact]
    public void SelectedTypeOption_WhenNoType_IsAll()
    {
        Assert.Equal("Все", _filter.SelectedTypeOption.Name);
    }

    [Fact]
    public void SelectedTypeOption_FollowsType()
    {
        _filter.Type = TransactionType.Income;

        Assert.Equal("Доходы", _filter.SelectedTypeOption.Name);
    }

    [Fact]
    public void SelectedTypeOption_SettingOption_ChangesType()
    {
        _filter.SelectedTypeOption = _filter.TypeOptions.Single(o => o.Value == TransactionType.Expense);

        Assert.Equal(TransactionType.Expense, _filter.Type);
    }

    [Fact]
    public void SelectedTypeOption_SettingNull_IsIgnored()
    {
        _filter.Type = TransactionType.Income;

        _filter.SelectedTypeOption = null!;

        Assert.Equal(TransactionType.Income, _filter.Type);
    }

    [Fact]
    public void SelectedAccountOption_WhenNoAccount_IsAllAccounts()
    {
        Assert.Equal("Все счета", _filter.SelectedAccountOption.Name);
    }

    [Fact]
    public void ToFilter_ConvertsDatesAndTrimsText()
    {
        _filter.From = new DateTime(2026, 11, 1);
        _filter.Text = "  кофе ";

        var result = _filter.ToFilter();

        Assert.Equal(new DateOnly(2026, 11, 1), result.From);
        Assert.Equal("кофе", result.Text);
    }
}