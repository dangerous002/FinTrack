using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Виджет «Последние операции»: пять самых свежих.</summary>
public sealed class RecentTransactionsWidgetViewModel : ViewModelBase
{
    private const int MaxItems = 5;

    private readonly ITransactionService _transactions;
    private readonly IClock _clock;

    // Номер последней начатой загрузки: ответ более старого запроса не должен затирать свежий.
    private int _loadVersion;

    private IReadOnlyList<RecentTransactionItem> _items = [];

    public RecentTransactionsWidgetViewModel(
        ITransactionService transactions,
        IClock clock,
        IMessenger messenger)
    {
        _transactions = transactions;
        _clock = clock;

        LoadCommand = new AsyncRelayCommand(LoadAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);

        // static: лямбда не захватывает this, иначе мессенджер держал бы виджет в памяти.
        messenger.Register<RecentTransactionsWidgetViewModel, TransactionsChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));
        // Переименование счёта или категории меняет подписи строк.
        messenger.Register<RecentTransactionsWidgetViewModel, AccountsChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));
        messenger.Register<RecentTransactionsWidgetViewModel, CategoriesChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));

        LoadCommand.Execute(null);
    }

    public IAsyncRelayCommand LoadCommand { get; }

    public IReadOnlyList<RecentTransactionItem> Items
    {
        get => _items;
        private set
        {
            if (SetProperty(ref _items, value))
                OnPropertyChanged(nameof(HasItems));
        }
    }

    public bool HasItems => Items.Count > 0;

    private async Task LoadAsync()
    {
        var version = ++_loadVersion;

        // Сервис отдаёт операции новыми сверху; берём первые пять.
        var all = await _transactions.QueryAsync(new TransactionFilter());
        if (version != _loadVersion)
            return;

        var today = _clock.Today;
        Items = all.Take(MaxItems).Select(t => ToItem(t, today)).ToList();
    }

    private static RecentTransactionItem ToItem(TransactionDto t, DateOnly today)
    {
        var date = TextFormats.ShortDate(t.Date, today);

        return t.Type switch
        {
            TransactionType.Transfer => new RecentTransactionItem(
                t.Id,
                "Перевод",
                $"{t.AccountName} → {t.TargetAccountName} · {date}",
                MoneyConverter.FormatMoney(t.Amount),
                t.Type,
                null),
            TransactionType.Income => new RecentTransactionItem(
                t.Id,
                t.CategoryName ?? "Без категории",
                $"{t.AccountName} · {date}",
                TextFormats.SignedMoney(t.Amount),
                t.Type,
                t.CategoryColor),
            _ => new RecentTransactionItem(
                t.Id,
                t.CategoryName ?? "Без категории",
                $"{t.AccountName} · {date}",
                TextFormats.SignedMoney(-t.Amount),
                t.Type,
                t.CategoryColor)
        };
    }
}