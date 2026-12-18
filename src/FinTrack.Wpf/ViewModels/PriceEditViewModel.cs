using System.ComponentModel.DataAnnotations;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Ручной ввод текущей цены позиции.</summary>
public sealed class PriceEditViewModel(IPortfolioService portfolios) : EditViewModelBase
{
    private int? _positionId;
    private string _positionName = string.Empty;
    private string _priceText = string.Empty;

    public override string Title => "Текущая цена";

    public string PositionName
    {
        get => _positionName;
        private set => SetProperty(ref _positionName, value);
    }

    [Required(ErrorMessage = "Введите цену.")]
    public string PriceText
    {
        get => _priceText;
        set => SetProperty(ref _priceText, value, true);
    }

    public void Load(PositionSummary position)
    {
        _positionId = position.Id;
        PositionName = position.Name;
        PriceText = NumberInput.ToText(position.CurrentPrice);
    }

    protected override async Task SaveAsync()
    {
        if (!NumberInput.TryParse(PriceText, out var price))
            throw new BusinessRuleException("Цена должна быть числом, например 250,50.");

        var id = _positionId ?? throw new InvalidOperationException("Не указана позиция.");

        await portfolios.SetCurrentPriceAsync(id, price);
    }
}