using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using FinTrack.Application.Dto;
using FinTrack.Domain.Enums;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Условия выборки операций, как их видит пользователь (панель фильтров).</summary>
public sealed class TransactionFilterViewModel : ObservableObject
{
    #region Fields
    private DateTime? _from;
    private DateTime? _to;
    private int? _accountId;
    private int? _categoryId;
    private TransactionType? _type;
    private string _text = string.Empty;
    private bool _isResetting;
    private IReadOnlyList<FilterOption<int?>> _accountOptions = [new(null, "Все счета")];
    private IReadOnlyList<FilterOption<int?>> _categoryOptions = [new(null, "Все категории")];

    /// <summary>Любое изменение условий; страница по нему перезагружает список.</summary>
    public event EventHandler? Changed;
    #endregion

    #region Properties
    public IReadOnlyList<FilterOption<TransactionType?>> TypeOptions { get; } =
[
    new(null, "Все"),
        new(TransactionType.Income, "Доходы"),
        new(TransactionType.Expense, "Расходы"),
        new(TransactionType.Transfer, "Переводы")
];

    public IReadOnlyList<FilterOption<int?>> AccountOptions
    {
        get => _accountOptions;
        private set => SetProperty(ref _accountOptions, value);
    }

    public IReadOnlyList<FilterOption<int?>> CategoryOptions
    {
        get => _categoryOptions;
        private set => SetProperty(ref _categoryOptions, value);
    }

    public DateTime? From
    {
        get => _from;
        set => Set(ref _from, value);
    }

    public DateTime? To
    {
        get => _to;
        set => Set(ref _to, value);
    }

    public int? AccountId
    {
        get => _accountId;
        set
        {
            Set(ref _accountId, value);
            OnPropertyChanged(nameof(SelectedAccountOption));
        }
    }

    public int? CategoryId
    {
        get => _categoryId;
        set
        {
            Set(ref _categoryId, value);
            OnPropertyChanged(nameof(SelectedCategoryOption));
        }
    }

    public TransactionType? Type
    {
        get => _type;
        set
        {
            Set(ref _type, value);
            OnPropertyChanged(nameof(SelectedTypeOption));
        }
    }

    // Пункты списков привязаны к ComboBox через SelectedItem: SelectedValue с null («Все») не работает.
    // null от самого ComboBox (он пишет его при замене списка) игнорируем.
    public FilterOption<int?> SelectedAccountOption
    {
        get => AccountOptions.FirstOrDefault(o => o.Value == AccountId) ?? AccountOptions[0];
        set
        {
            if (value is not null)
                AccountId = value.Value;
        }
    }

    public FilterOption<int?> SelectedCategoryOption
    {
        get => CategoryOptions.FirstOrDefault(o => o.Value == CategoryId) ?? CategoryOptions[0];
        set
        {
            if (value is not null)
                CategoryId = value.Value;
        }
    }

    public FilterOption<TransactionType?> SelectedTypeOption
    {
        get => TypeOptions.First(o => o.Value == Type);
        set
        {
            if (value is not null)
                Type = value.Value;
        }
    }

    public string Text
    {
        get => _text;
        set => Set(ref _text, value);
    }
    #endregion

    #region Methods
    public void SetOptions(IReadOnlyList<AccountBalanceDto> accounts, IReadOnlyList<CategoryDto> categories)
    {
        AccountOptions =
        [
            new FilterOption<int?>(null, "Все счета"),
            .. accounts.OrderBy(a => a.Name).Select(a => new FilterOption<int?>(a.Id, a.Name))
        ];

        CategoryOptions =
        [
            new FilterOption<int?>(null, "Все категории"),
            .. CategoryOption.Build(categories).Select(c => new FilterOption<int?>(c.Id, c.Name))
        ];

        OnPropertyChanged(nameof(SelectedAccountOption));
        OnPropertyChanged(nameof(SelectedCategoryOption));
    }

    /// <summary>Сбрасывает все условия и сообщает об изменении один раз.</summary>
    public void Reset()
    {
        _isResetting = true;
        From = null;
        To = null;
        AccountId = null;
        CategoryId = null;
        Type = null;
        Text = string.Empty;
        _isResetting = false;

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public TransactionFilter ToFilter() => new(
        From: ToDateOnly(From),
        To: ToDateOnly(To),
        AccountId: AccountId,
        CategoryId: CategoryId,
        Type: Type,
        Text: string.IsNullOrWhiteSpace(Text) ? null : Text.Trim());

    private static DateOnly? ToDateOnly(DateTime? value)
        => value is { } date ? DateOnly.FromDateTime(date) : null;

    private void Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (SetProperty(ref field, value, propertyName) && !_isResetting)
            Changed?.Invoke(this, EventArgs.Empty);
    } 
    #endregion
}