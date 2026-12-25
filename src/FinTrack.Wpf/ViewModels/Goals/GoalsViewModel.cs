using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Exceptions;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Services;

namespace FinTrack.Wpf.ViewModels;

public sealed class GoalsViewModel : PageViewModelBase
{
    #region Fields
    private readonly IGoalService _goals;
    private readonly IDialogService _dialogs;
    private readonly IClock _clock;
    private IReadOnlyList<GoalItem> _items = [];
    private string _achievedText = string.Empty;
    private string _monthlyTotalText = string.Empty;
    #endregion

    #region Constructor
    public GoalsViewModel(IGoalService goals, IDialogService dialogs, IClock clock, IMessenger messenger) : base("Цели")
    {
        _goals = goals;
        _dialogs = dialogs;
        _clock = clock;

        AddCommand = new AsyncRelayCommand(AddAsync);
        EditCommand = new AsyncRelayCommand<GoalItem>(EditAsync);
        DeleteCommand = new AsyncRelayCommand<GoalItem>(DeleteAsync);

        // Прогресс зависит от целей, остатков счетов, операций и стоимости портфелей.
        ReloadOn<GoalsChanged>(messenger);
        ReloadOn<AccountsChanged>(messenger);
        ReloadOn<TransactionsChanged>(messenger);
        ReloadOn<InvestmentsChanged>(messenger);

        LoadCommand.Execute(null);
    }
    #endregion

    #region Commands
    public IAsyncRelayCommand AddCommand { get; }
    public IAsyncRelayCommand<GoalItem> EditCommand { get; }
    public IAsyncRelayCommand<GoalItem> DeleteCommand { get; }
    #endregion

    #region Properties
    public IReadOnlyList<GoalItem> Items
    {
        get => _items;
        private set
        {
            if (SetProperty(ref _items, value))
                OnPropertyChanged(nameof(IsEmpty));
        }
    }

    public bool IsEmpty => Items.Count == 0;

    /// <summary>«1 из 3».</summary>
    public string AchievedText
    {
        get => _achievedText;
        private set => SetProperty(ref _achievedText, value);
    }

    /// <summary>Сколько всего нужно откладывать в месяц по целям в процессе; «—», если таких нет.</summary>
    public string MonthlyTotalText
    {
        get => _monthlyTotalText;
        private set => SetProperty(ref _monthlyTotalText, value);
    }
    #endregion

    #region Methods
    protected override async Task<Action> LoadCoreAsync()
    {
        var today = _clock.Today;
        var progress = await _goals.GetProgressAsync(today);

        var items = progress.Select(g => new GoalItem(g, today)).ToList();
        var achieved = items.Count(i => i.IsAchieved);
        var monthly = items.Where(i => i.IsInProgress).Sum(i => i.Goal.MonthlyContribution ?? 0m);

        return () =>
        {
            Items = items;
            AchievedText = $"{achieved} из {items.Count}";
            MonthlyTotalText = monthly > 0m ? MoneyConverter.FormatMoney(monthly) : "—";
        };
    }

    private async Task AddAsync()
    {
        // Результат диалога не нужен: после сохранения придёт GoalsChanged.
        await _dialogs.ShowDialogAsync<GoalEditViewModel>();
    }

    private async Task EditAsync(GoalItem? goal)
    {
        if (goal is null)
            return;

        await _dialogs.ShowDialogAsync<GoalEditViewModel>(form => form.Load(goal.Goal));
    }

    private async Task DeleteAsync(GoalItem? goal)
    {
        if (goal is null)
            return;

        var confirmed = await _dialogs.ConfirmDeleteAsync("цели", "цель", goal.Name, "Деньги на счёте или в портфеле останутся на месте.");

        if (!confirmed)
            return;

        try
        {
            await _goals.DeleteAsync(goal.Goal.Id);
        }
        catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
        {
            _dialogs.ShowError(ex.Message);
        }
    } 
    #endregion
}