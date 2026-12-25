using CommunityToolkit.Mvvm.Input;
using FinTrack.Application.Settings;
using FinTrack.Domain.Enums;
using FinTrack.Wpf.Services;
using System.IO;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Экран «Настройки»: период по умолчанию, а также где лежат данные и журнал.</summary>
public sealed class SettingsViewModel : PageViewModelBase
{
    #region Fields
    public const string SaveFailedMessage = "Не удалось сохранить настройки. Проверьте права на папку с данными и свободное место на диске.";
    private readonly ISettingsService _settings;
    private readonly IDialogService _dialogs;
    private PeriodKind _defaultPeriodKind;
    private readonly IThemeService _themeService;
    private AppTheme _theme;
    #endregion

    #region Constructor
    public SettingsViewModel(ISettingsService settings, IDialogService dialogs, IThemeService themeService) : base("Настройки")
    {
        _settings = settings;
        _dialogs = dialogs;
        _themeService = themeService;
        _defaultPeriodKind = settings.Current.DefaultPeriodKind;
        _theme = settings.Current.Theme;

        DataFolder = Path.GetDirectoryName(settings.FilePath) ?? string.Empty;
        LogFolder = Path.Combine(DataFolder, "logs");

        SelectPeriodKindCommand = new RelayCommand<PeriodKind>(SelectPeriodKind);
        SelectThemeCommand = new RelayCommand<AppTheme>(SelectTheme);
    }
    #endregion

    #region Commands
    public IRelayCommand<PeriodKind> SelectPeriodKindCommand { get; }
    public IRelayCommand<AppTheme> SelectThemeCommand { get; }
    #endregion

    #region Properties
    public bool IsMonth => _defaultPeriodKind == PeriodKind.Month;
    public bool IsQuarter => _defaultPeriodKind == PeriodKind.Quarter;
    public bool IsYear => _defaultPeriodKind == PeriodKind.Year;
    public bool IsLightTheme => _theme == AppTheme.Light;
    public bool IsDarkTheme => _theme == AppTheme.Dark;
    /// <summary>Папка, где лежат база данных (fintrack.db) и файл настроек.</summary>
    public string DataFolder { get; }
    public string LogFolder { get; }
    #endregion

    #region Methods
    private void SelectPeriodKind(PeriodKind kind)
    {
        if (kind == _defaultPeriodKind)
            return;

        try
        {
            _settings.Save(_settings.Current with { DefaultPeriodKind = kind });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Выбор на экране остаётся прежним: он всегда показывает то, что реально сохранено.
            _dialogs.ShowError(SaveFailedMessage);
            OnPeriodKindChanged();
            return;
        }

        _defaultPeriodKind = kind;
        OnPeriodKindChanged();
    }

    private void SelectTheme(AppTheme theme)
    {
        if (theme == _theme)
            return;

        try
        {
            _settings.Save(_settings.Current with { Theme = theme });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Тема не применяется, пока выбор не сохранён: экран всегда показывает то, что будет после перезапуска.
            _dialogs.ShowError(SaveFailedMessage);
            OnThemeChanged();
            return;
        }

        _theme = theme;
        _themeService.Apply(theme);
        OnThemeChanged();
    }

    // Уведомление нужно и после неудачи: RadioButton мог сам переключиться визуально.
    private void OnThemeChanged()
    {
        OnPropertyChanged(nameof(IsLightTheme));
        OnPropertyChanged(nameof(IsDarkTheme));
    }

    // Уведомление нужно и после неудачи: RadioButton мог сам переключиться визуально.
    private void OnPeriodKindChanged()
    {
        OnPropertyChanged(nameof(IsMonth));
        OnPropertyChanged(nameof(IsQuarter));
        OnPropertyChanged(nameof(IsYear));
    } 
    #endregion
}