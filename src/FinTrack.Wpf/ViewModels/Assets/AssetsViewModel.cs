using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;
using FinTrack.Wpf.Services;

namespace FinTrack.Wpf.ViewModels;

public sealed class AssetsViewModel : PageViewModelBase
{
    #region Fields
    private static readonly IReadOnlyList<AssetFilterOption<AssetGroup>> GroupOptions =
[
    new("Все группы", null),
        .. Enum.GetValues<AssetGroup>().Select(g => new AssetFilterOption<AssetGroup>(AssetTexts.Group(g), g))
];

    private static readonly IReadOnlyList<AssetFilterOption<AssetStatus>> StatusOptions =
    [
        new("Все статусы", null),
        .. Enum.GetValues<AssetStatus>().Select(s => new AssetFilterOption<AssetStatus>(AssetTexts.Status(s), s))
    ];

    private readonly IAssetService _assets;
    private readonly IDialogService _dialogs;
    private readonly IClock _clock;

    private IReadOnlyList<AssetItem> _all = [];
    private IReadOnlyList<AssetItem> _items = [];
    private AssetFilterOption<AssetGroup> _groupFilter = GroupOptions[0];
    private AssetFilterOption<AssetStatus> _statusFilter = StatusOptions[0];
    private string _valueText = string.Empty;
    private string _activeCountText = string.Empty;
    private string _soldProfitText = string.Empty;
    #endregion

    #region Constructor
    public AssetsViewModel(IAssetService assets, IDialogService dialogs, IClock clock, IMessenger messenger) : base("Имущество")
    {
        _assets = assets;
        _dialogs = dialogs;
        _clock = clock;

        ToggleForSaleCommand = new AsyncRelayCommand<AssetItem>(ToggleForSaleAsync);
        DeleteCommand = new AsyncRelayCommand<AssetItem>(DeleteAsync);
        AddCommand = new AsyncRelayCommand(AddAsync);
        EditCommand = new AsyncRelayCommand<AssetItem>(EditAsync);
        SellCommand = new AsyncRelayCommand<AssetItem>(SellAsync);

        // Название счёта в проданной вещи берётся из счетов.
        ReloadOn<AssetsChanged>(messenger);
        ReloadOn<AccountsChanged>(messenger);

        LoadCommand.Execute(null);
    }
    #endregion

    #region Commands
    public IAsyncRelayCommand<AssetItem> ToggleForSaleCommand { get; }

    public IAsyncRelayCommand<AssetItem> DeleteCommand { get; }

    public IAsyncRelayCommand AddCommand { get; }

    public IAsyncRelayCommand<AssetItem> EditCommand { get; }

    public IAsyncRelayCommand<AssetItem> SellCommand { get; }
    #endregion

    #region Properties
    public IReadOnlyList<AssetFilterOption<AssetGroup>> GroupFilters => GroupOptions;

    public IReadOnlyList<AssetFilterOption<AssetStatus>> StatusFilters => StatusOptions;

    public AssetFilterOption<AssetGroup> SelectedGroupFilter
    {
        get => _groupFilter;
        set
        {
            if (SetProperty(ref _groupFilter, value ?? GroupOptions[0]))
                ApplyFilters();
        }
    }

    public AssetFilterOption<AssetStatus> SelectedStatusFilter
    {
        get => _statusFilter;
        set
        {
            if (SetProperty(ref _statusFilter, value ?? StatusOptions[0]))
                ApplyFilters();
        }
    }

    /// <summary>Имущество с учётом фильтров.</summary>
    public IReadOnlyList<AssetItem> Items
    {
        get => _items;
        private set
        {
            if (SetProperty(ref _items, value))
            {
                OnPropertyChanged(nameof(IsEmpty));
                OnPropertyChanged(nameof(EmptyText));
            }
        }
    }

    public bool IsEmpty => Items.Count == 0;
    public string EmptyText => _all.Count == 0 ? "Имущества пока нет. Добавьте его кнопкой «+ Имущество»." : "Ничего не найдено. Измените фильтры.";

    /// <summary>Стоимость имущества «На складе» и «В продаже».</summary>
    public string ValueText
    {
        get => _valueText;
        private set => SetProperty(ref _valueText, value);
    }

    /// <summary>Сколько вещей ещё не продано.</summary>
    public string ActiveCountText
    {
        get => _activeCountText;
        private set => SetProperty(ref _activeCountText, value);
    }

    /// <summary>Суммарная прибыль (или убыток) по проданному.</summary>
    public string SoldProfitText
    {
        get => _soldProfitText;
        private set => SetProperty(ref _soldProfitText, value);
    }
    #endregion

    #region Methods
    protected override async Task<Action> LoadCoreAsync()
    {
        var today = _clock.Today;

        // Два независимых запроса к базе идут параллельно.
        var listTask = _assets.GetAllAsync();
        var summaryTask = _assets.GetSummaryAsync();
        await Task.WhenAll(listTask, summaryTask);

        var all = (await listTask).Select(a => new AssetItem(a, today)).ToList();
        var summary = await summaryTask;

        return () =>
        {
            _all = all;
            ApplyFilters();

            // Подпись пустого списка зависит от того, есть ли имущество вообще.
            OnPropertyChanged(nameof(EmptyText));

            ValueText = MoneyConverter.FormatMoney(summary.Value);
            ActiveCountText = summary.ActiveCount.ToString();
            SoldProfitText = TextFormats.SignedMoney(summary.SoldProfit);
        };
    }

    private void ApplyFilters()
    {
        Items = _all
            .Where(i => _groupFilter.Value is not { } group || i.Asset.Group == group)
            .Where(i => _statusFilter.Value is not { } status || i.Asset.Status == status)
            .ToList();
    }

    private async Task AddAsync()
    {
        // Результат диалога не нужен: после сохранения придёт AssetsChanged.
        await _dialogs.ShowDialogAsync<AssetEditViewModel>();
    }

    private async Task EditAsync(AssetItem? item)
    {
        if (item is null)
            return;

        await _dialogs.ShowDialogAsync<AssetEditViewModel>(form => form.Load(item.Asset));
    }

    private async Task SellAsync(AssetItem? item)
    {
        if (item is null)
            return;

        // После продажи придут AssetsChanged и TransactionsChanged: список и капитал обновятся сами.
        await _dialogs.ShowDialogAsync<SellAssetViewModel>(form => form.Load(item.Asset));
    }

    private async Task ToggleForSaleAsync(AssetItem? item)
    {
        if (item is null)
            return;

        try
        {
            await _assets.SetForSaleAsync(item.Asset.Id, forSale: !item.IsForSale);
        }
        catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
        {
            _dialogs.ShowError(ex.Message);
        }
    }

    private async Task DeleteAsync(AssetItem? item)
    {
        if (item is null)
            return;

        var confirmed = await _dialogs.ConfirmDeleteAsync("имущества", "имущество", item.Name);

        if (!confirmed)
            return;

        try
        {
            await _assets.DeleteAsync(item.Asset.Id);
        }
        catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
        {
            _dialogs.ShowError(ex.Message);
        }
    } 
    #endregion
}