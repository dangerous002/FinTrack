using CommunityToolkit.Mvvm.Input;
using FinTrack.Application.Settings;
using FinTrack.Domain.Enums;
using FinTrack.Wpf.Services;
using System.IO;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Экран «Настройки»: период по умолчанию, а также где лежат данные и журнал.</summary>
public sealed class SettingsViewModel : PageViewModelBase
{
    public const string SaveFailedMessage =
        "Не удалось сохранить настройки. Проверьте права на папку с данными и свободное место на диске.";

    private readonly ISettingsService _settings;
    private readonly IDialogService _dialogs;

    private PeriodKind _defaultPeriodKind;

    public SettingsViewModel(ISettingsService settings, IDialogService dialogs)
        : base("Настройки")
    {
        _settings = settings;
        _dialogs = dialogs;
        _defaultPeriodKind = settings.Current.DefaultPeriodKind;

        DataFolder = Path.GetDirectoryName(settings.FilePath) ?? string.Empty;
        LogFolder = Path.Combine(DataFolder, "logs");

        SelectPeriodKindCommand = new RelayCommand<PeriodKind>(SelectPeriodKind);
    }

    public IRelayCommand<PeriodKind> SelectPeriodKindCommand { get; }

    public bool IsMonth => _defaultPeriodKind == PeriodKind.Month;

    public bool IsQuarter => _defaultPeriodKind == PeriodKind.Quarter;

    public bool IsYear => _defaultPeriodKind == PeriodKind.Year;

    /// <summary>Папка, где лежат база данных (fintrack.db) и файл настроек.</summary>
    public string DataFolder { get; }

    public string LogFolder { get; }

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

    // Уведомление нужно и после неудачи: RadioButton мог сам переключиться визуально.
    private void OnPeriodKindChanged()
    {
        OnPropertyChanged(nameof(IsMonth));
        OnPropertyChanged(nameof(IsQuarter));
        OnPropertyChanged(nameof(IsYear));
    }
}