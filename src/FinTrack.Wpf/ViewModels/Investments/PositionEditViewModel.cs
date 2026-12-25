using System.ComponentModel.DataAnnotations;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Wpf.ViewModels;

public sealed class PositionEditViewModel(IPortfolioService portfolios) : EditViewModelBase
{
    #region Fields
    private int? _portfolioId;
    private int? _editingId;
    private string _name = string.Empty;
    private InstrumentType _type = InstrumentType.Stock;
    private string _priceText = string.Empty;
    #endregion

    #region Properties
    public override string Title => IsEditing ? "Изменение позиции" : "Новая позиция";
    public bool IsEditing => _editingId is not null;
    /// <summary>Режим создания: только тогда в форме есть поле цены (цену существующей позиции меняет отдельная форма).</summary>
    public bool IsNew => !IsEditing;
    /// <summary>Тип выбирается только при создании: у существующей позиции он не меняется.</summary>
    public bool IsTypeEditable => !IsEditing;

    [Required(ErrorMessage = "Введите название позиции.")]
    [MaxLength(100, ErrorMessage = "Название не длиннее 100 символов.")]
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value, true);
    }

    public InstrumentType Type
    {
        get => _type;
        set
        {
            if (!SetProperty(ref _type, value))
                return;

            OnPropertyChanged(nameof(IsStock));
            OnPropertyChanged(nameof(IsBond));
            OnPropertyChanged(nameof(IsCrypto));
            OnPropertyChanged(nameof(IsMetal));
        }
    }

    // Четыре переключателя типа (RadioButton) привязаны к этим свойствам.
    public bool IsStock
    {
        get => Type == InstrumentType.Stock;
        set { if (value) Type = InstrumentType.Stock; }
    }

    public bool IsBond
    {
        get => Type == InstrumentType.Bond;
        set { if (value) Type = InstrumentType.Bond; }
    }

    public bool IsCrypto
    {
        get => Type == InstrumentType.Crypto;
        set { if (value) Type = InstrumentType.Crypto; }
    }

    public bool IsMetal
    {
        get => Type == InstrumentType.PreciousMetal;
        set { if (value) Type = InstrumentType.PreciousMetal; }
    }

    [Required(ErrorMessage = "Введите текущую цену.")]
    public string PriceText
    {
        get => _priceText;
        set => SetProperty(ref _priceText, value, true);
    }
    #endregion

    #region Methods
    /// <summary>Режим создания: в каком портфеле появится позиция.</summary>
    public void ForPortfolio(int portfolioId) => _portfolioId = portfolioId;

    /// <summary>Режим изменения: форма заполняется данными существующей позиции.</summary>
    public void Load(PositionSummary position)
    {
        _editingId = position.Id;
        _portfolioId = position.PortfolioId;

        Name = position.Name;
        Type = position.InstrumentType;
        PriceText = NumberInput.ToText(position.CurrentPrice);

        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(IsNew));
        OnPropertyChanged(nameof(IsTypeEditable));
        OnPropertyChanged(nameof(Title));
    }

    protected override async Task SaveAsync()
    {
        if (_editingId is { } id)
        {
            await portfolios.UpdatePositionAsync(new UpdatePositionRequest(id, Name));
            return;
        }

        if (!NumberInput.TryParse(PriceText, out var price))
            throw new BusinessRuleException("Цена должна быть числом, например 250,50.");

        var portfolioId = _portfolioId
                          ?? throw new InvalidOperationException("Для новой позиции не указан портфель.");

        await portfolios.CreatePositionAsync(new CreatePositionRequest(portfolioId, Name, Type, price));
    } 
    #endregion
}