using FinTrack.Application.Settings;

namespace FinTrack.UnitTests.Fakes;

public sealed class FakeSettingsService(AppSettings? initial = null) : ISettingsService
{
    public AppSettings Current { get; private set; } = initial ?? new AppSettings();

    public string FilePath { get; set; } = @"C:\Data\FinTrack\settings.json";

    /// <summary>Если задано, <see cref="Save"/> бросает это исключение.</summary>
    public Exception? SaveError { get; set; }

    public int SaveCount { get; private set; }

    public void Save(AppSettings settings)
    {
        if (SaveError is not null)
            throw SaveError;

        Current = settings;
        SaveCount++;
    }
}