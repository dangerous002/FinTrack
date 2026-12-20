namespace FinTrack.Application.Messages;

/// <summary>Сколько заняла загрузка экрана или виджета (от запроса до записи данных в свойства).</summary>
public sealed record LoadMeasured(string Name, TimeSpan Elapsed);