using FinTrack.Domain.Enums;

namespace FinTrack.Wpf.Services;

public interface IThemeService
{
    /// <summary>Тема, которая сейчас применена к окнам.</summary>
    AppTheme Current { get; }

    /// <summary>Переключает оформление всех окон на лету.</summary>
    void Apply(AppTheme theme);
}