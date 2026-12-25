using System.ComponentModel.DataAnnotations;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;

namespace FinTrack.Wpf.ViewModels;

public sealed class PortfolioEditViewModel(IPortfolioService portfolios) : EditViewModelBase
{
    private int? _editingId;
    private string _name = string.Empty;

    public override string Title => _editingId is not null ? "Изменение портфеля" : "Новый портфель";

    [Required(ErrorMessage = "Введите название портфеля.")]
    [MaxLength(100, ErrorMessage = "Название не длиннее 100 символов.")]
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value, true);
    }

    /// <summary>Заполняет форму данными существующего портфеля (режим изменения).</summary>
    public void Load(PortfolioSummary portfolio)
    {
        _editingId = portfolio.Id;
        Name = portfolio.Name;
        OnPropertyChanged(nameof(Title));
    }

    protected override async Task SaveAsync()
    {
        if (_editingId is { } id)
            await portfolios.UpdatePortfolioAsync(new UpdatePortfolioRequest(id, Name));
        else
            await portfolios.CreatePortfolioAsync(new CreatePortfolioRequest(Name));
    }
}