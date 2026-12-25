using FinTrack.Application.Settings;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class SettingsViewModelTests
{
    private readonly FakeSettingsService _settings = new();
    private readonly FakeDialogService _dialogs = new();

    private readonly FakeThemeService _theme = new();

    private SettingsViewModel Create() => new(_settings, _dialogs, _theme);

    [Fact]
    public void Title_IsSettings()
    {
        Assert.Equal("Настройки", Create().Title);
    }

    [Fact]
    public void Initially_ShowsSavedPeriodKind()
    {
        _settings.Save(new AppSettings(PeriodKind.Quarter));

        var viewModel = Create();

        Assert.True(viewModel.IsQuarter);
        Assert.False(viewModel.IsMonth);
    }

    [Fact]
    public void ShowsDataAndLogFolders()
    {
        var viewModel = Create();

        Assert.Equal(@"C:\Data\FinTrack", viewModel.DataFolder);
        Assert.Equal(@"C:\Data\FinTrack\logs", viewModel.LogFolder);
    }

    [Fact]
    public void SelectPeriodKind_SavesImmediately_AndUpdatesFlags()
    {
        var viewModel = Create();

        viewModel.SelectPeriodKindCommand.Execute(PeriodKind.Year);

        Assert.Equal(PeriodKind.Year, _settings.Current.DefaultPeriodKind);
        Assert.True(viewModel.IsYear);
        Assert.False(viewModel.IsMonth);
    }

    [Fact]
    public void SelectPeriodKind_KeepsOtherSettings()
    {
        _settings.Save(new AppSettings(PeriodKind.Month, AppTheme.Dark));
        var viewModel = Create();

        viewModel.SelectPeriodKindCommand.Execute(PeriodKind.Quarter);

        Assert.Equal(AppTheme.Dark, _settings.Current.Theme);
    }

    [Fact]
    public void SelectPeriodKind_SameKind_DoesNotSave()
    {
        var viewModel = Create();
        var before = _settings.SaveCount;

        viewModel.SelectPeriodKindCommand.Execute(PeriodKind.Month);

        Assert.Equal(before, _settings.SaveCount);
    }

    [Fact]
    public void SelectPeriodKind_SaveFails_ShowsErrorAndKeepsOldChoice()
    {
        _settings.SaveError = new IOException("диск только для чтения");
        var viewModel = Create();

        viewModel.SelectPeriodKindCommand.Execute(PeriodKind.Year);

        Assert.Equal([SettingsViewModel.SaveFailedMessage], _dialogs.Errors);
        Assert.True(viewModel.IsMonth);
        Assert.False(viewModel.IsYear);
    }

    [Fact]
    public void SelectPeriodKind_RaisesPropertyChanged()
    {
        var viewModel = Create();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        viewModel.SelectPeriodKindCommand.Execute(PeriodKind.Quarter);

        Assert.Contains(nameof(SettingsViewModel.IsQuarter), raised);
        Assert.Contains(nameof(SettingsViewModel.IsMonth), raised);
    }


    // ---------- Тема ----------

    [Fact]
    public void Initially_ShowsSavedTheme()
    {
        _settings.Save(new AppSettings(PeriodKind.Month, AppTheme.Dark));

        var viewModel = Create();

        Assert.True(viewModel.IsDarkTheme);
        Assert.False(viewModel.IsLightTheme);
    }

    [Fact]
    public void SelectTheme_SavesAppliesAndUpdatesFlags()
    {
        var viewModel = Create();

        viewModel.SelectThemeCommand.Execute(AppTheme.Dark);

        Assert.Equal(AppTheme.Dark, _settings.Current.Theme);
        Assert.Equal([AppTheme.Dark], _theme.Applied);
        Assert.True(viewModel.IsDarkTheme);
        Assert.False(viewModel.IsLightTheme);
    }

    [Fact]
    public void SelectTheme_KeepsOtherSettings()
    {
        _settings.Save(new AppSettings(PeriodKind.Year, AppTheme.Light));
        var viewModel = Create();

        viewModel.SelectThemeCommand.Execute(AppTheme.Dark);

        Assert.Equal(PeriodKind.Year, _settings.Current.DefaultPeriodKind);
    }

    [Fact]
    public void SelectTheme_SameTheme_DoesNotSaveOrApply()
    {
        var viewModel = Create();
        var before = _settings.SaveCount;

        viewModel.SelectThemeCommand.Execute(AppTheme.Light);

        Assert.Equal(before, _settings.SaveCount);
        Assert.Empty(_theme.Applied);
    }

    [Fact]
    public void SelectTheme_SaveFails_ShowsErrorAndDoesNotApply()
    {
        _settings.SaveError = new IOException("диск только для чтения");
        var viewModel = Create();

        viewModel.SelectThemeCommand.Execute(AppTheme.Dark);

        Assert.Equal([SettingsViewModel.SaveFailedMessage], _dialogs.Errors);
        Assert.True(viewModel.IsLightTheme);
        Assert.Empty(_theme.Applied);
    }

    [Fact]
    public void SelectTheme_RaisesPropertyChanged()
    {
        var viewModel = Create();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        viewModel.SelectThemeCommand.Execute(AppTheme.Dark);

        Assert.Contains(nameof(SettingsViewModel.IsDarkTheme), raised);
        Assert.Contains(nameof(SettingsViewModel.IsLightTheme), raised);
    }
}