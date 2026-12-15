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
public sealed class RecentTransactionsWidgetViewModel : ReloadableViewModel
{
    private const int MaxItems = 5;

    private readonly ITransactionService _transactions;
    private readonly IClock _clock;

    private IReadOnlyList<RecentTransactionItem> _items = [];

    public RecentTransactionsWidgetViewModel(
        ITransactionService transactions,
        IClock clock,
        IMessenger messenger)
    {
        _transactions = transactions;
        _clock = clock;

        ReloadOn<TransactionsChanged>(messenger);
        // Переименование счёта или категории меняет подписи строк.
        ReloadOn<AccountsChanged>(messenger);
        ReloadOn<CategoriesChanged>(messenger);

        LoadCommand.Execute(null);
    }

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

    protected override async Task<Action> LoadCoreAsync()
    {
        // Сервис отдаёт операции новыми сверху; берём первые пять.
        var all = await _transactions.QueryAsync(new TransactionFilter());

        var today = _clock.Today;
        var items = all.Take(MaxItems).Select(t => ToItem(t, today)).ToList();

        return () => Items = items;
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