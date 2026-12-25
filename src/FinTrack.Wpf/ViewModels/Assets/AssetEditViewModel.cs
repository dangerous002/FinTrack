using System.ComponentModel.DataAnnotations;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.Wpf.Formatting;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Пункт списка групп в форме.</summary>
public sealed record AssetGroupOption(string Caption, AssetGroup Value);

/// <summary>Создание и изменение имущества. Статус меняется на экране списка, а продажа вынесена в отдельную форму.</summary>
public sealed class AssetEditViewModel : EditViewModelBase
{
    #region Fields
    private static readonly IReadOnlyList<AssetGroupOption> Options =
    [.. Enum.GetValues<AssetGroup>().Select(g => new AssetGroupOption(AssetTexts.Group(g), g))];

    private readonly IAssetService _assets;

    private int? _editingId;
    private string _name = string.Empty;
    private AssetGroup _group = AssetGroup.Electronics;
    private string _purchaseText = string.Empty;
    private string _extraCostsText = string.Empty;

    #endregion

    #region Constructor
    public AssetEditViewModel(IAssetService assets)
    {
        _assets = assets;
    }
    #endregion

    #region Properties
    public override string Title => IsEditing ? "Изменение имущества" : "Новое имущество";

    public bool IsEditing => _editingId is not null;

    public IReadOnlyList<AssetGroupOption> GroupOptions => Options;

    [Required(ErrorMessage = "Введите название.")]
    [MaxLength(100, ErrorMessage = "Название не длиннее 100 символов.")]
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value, true);
    }

    public AssetGroup Group
    {
        get => _group;
        set => SetProperty(ref _group, value);
    }

    [Required(ErrorMessage = "Введите закупочную цену.")]
    public string PurchaseText
    {
        get => _purchaseText;
        set => SetProperty(ref _purchaseText, value, true);
    }

    /// <summary>Доставка, ремонт, оформление и т. п. Можно оставить пустым.</summary>
    public string ExtraCostsText
    {
        get => _extraCostsText;
        set => SetProperty(ref _extraCostsText, value);
    }
    #endregion

    #region Methods
    /// <summary>Заполняет форму существующим имуществом (режим изменения).</summary>
    public void Load(AssetDto asset)
    {
        _editingId = asset.Id;

        Name = asset.Name;
        Group = asset.Group;
        PurchaseText = NumberInput.ToText(asset.PurchasePrice);
        ExtraCostsText = asset.ExtraCosts == 0m ? string.Empty : NumberInput.ToText(asset.ExtraCosts);

        // Изменился заголовок: обновляем всё.
        OnPropertyChanged(string.Empty);
    }

    protected override async Task SaveAsync()
    {
        if (!NumberInput.TryParse(PurchaseText, out var purchase))
            throw new BusinessRuleException("Закупочная цена должна быть числом, например 100000.");

        var extra = 0m;
        if (!string.IsNullOrWhiteSpace(ExtraCostsText) && !NumberInput.TryParse(ExtraCostsText, out extra))
            throw new BusinessRuleException("Дополнительные расходы должны быть числом, например 5000 (или оставьте поле пустым).");

        if (_editingId is { } id)
            await _assets.UpdateAsync(new UpdateAssetRequest(id, Name, Group, purchase, extra));
        else
            await _assets.CreateAsync(new CreateAssetRequest(Name, Group, purchase, extra));
    } 
    #endregion
}