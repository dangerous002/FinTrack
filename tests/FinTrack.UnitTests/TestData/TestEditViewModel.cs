using System.ComponentModel.DataAnnotations;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.TestData;

/// <summary>Минимальная форма для проверки EditViewModelBase.</summary>
public sealed class TestEditViewModel : EditViewModelBase
{
    private string _name = string.Empty;

    public override string Title => "Тест";

    [Required(ErrorMessage = "Введите название.")]
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value, true);
    }

    public int SaveCalls { get; private set; }

    public Exception? ExceptionOnSave { get; init; }

    protected override Task SaveAsync()
    {
        if (ExceptionOnSave is not null)
            throw ExceptionOnSave;

        SaveCalls++;
        return Task.CompletedTask;
    }
}