using FinTrack.Domain.Enums;
using FinTrack.Wpf.Services;

namespace FinTrack.UnitTests.Fakes;

public sealed class FakeThemeService : IThemeService
{
    public AppTheme Current { get; private set; } = AppTheme.Light;

    public List<AppTheme> Applied { get; } = [];

    public void Apply(AppTheme theme)
    {
        Current = theme;
        Applied.Add(theme);
    }
}