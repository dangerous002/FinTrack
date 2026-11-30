namespace FinTrack.Infrastructure.Platform;

public static class DatabasePathProvider
{
    /// <summary>Путь к файлу базы: %LocalAppData%\FinTrack\fintrack.db. Папка создаётся при необходимости.</summary>
    public static string GetDatabasePath()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FinTrack");

        Directory.CreateDirectory(folder);

        return Path.Combine(folder, "fintrack.db");
    }
}