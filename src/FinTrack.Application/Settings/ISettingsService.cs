namespace FinTrack.Application.Settings;

public interface ISettingsService
{
    /// <summary>Текущие настройки (прочитаны при запуске, после сохранения обновляются).</summary>
    AppSettings Current { get; }

    /// <summary>Путь к файлу настроек; рядом с ним лежат база данных и журналы.</summary>
    string FilePath { get; }

    /// <summary>Сохраняет настройки сразу. При ошибке записи бросает <see cref="IOException"/>, <see cref="Current"/> не меняется.</summary>
    void Save(AppSettings settings);
}