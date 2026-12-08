using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.Wpf.Services;

namespace FinTrack.Wpf.ViewModels;

public sealed class CategoriesViewModel : PageViewModelBase
{
    private readonly ICategoryService _categories;
    private readonly IDialogService _dialogs;

    private bool _showArchived;
    private IReadOnlyList<CategoryGroup> _groups = [];

    public CategoriesViewModel(ICategoryService categories, IDialogService dialogs, IMessenger messenger) : base("Категории")
    {
        _categories = categories;
        _dialogs = dialogs;

        LoadCommand = new AsyncRelayCommand(LoadAsync);
        AddCommand = new AsyncRelayCommand(AddAsync);
        AddSubcategoryCommand = new AsyncRelayCommand<CategoryDto>(AddSubcategoryAsync);
        EditCommand = new AsyncRelayCommand<CategoryDto>(EditAsync);
        ArchiveCommand = new AsyncRelayCommand<CategoryDto>(ArchiveAsync);
        DeleteCommand = new AsyncRelayCommand<CategoryDto>(DeleteAsync);

        // static: лямбда не захватывает this (иначе мессенджер держал бы страницу в памяти).
        messenger.Register<CategoriesViewModel, CategoriesChanged>(this, static (recipient, _) => recipient.LoadCommand.Execute(null));

        LoadCommand.Execute(null);
    }

    public IAsyncRelayCommand LoadCommand { get; }

    public IAsyncRelayCommand AddCommand { get; }

    public IAsyncRelayCommand<CategoryDto> AddSubcategoryCommand { get; }

    public IAsyncRelayCommand<CategoryDto> EditCommand { get; }

    public IAsyncRelayCommand<CategoryDto> ArchiveCommand { get; }

    public IAsyncRelayCommand<CategoryDto> DeleteCommand { get; }

    public IReadOnlyList<CategoryGroup> Groups
    {
        get => _groups;
        private set => SetProperty(ref _groups, value);
    }

    public bool ShowArchived
    {
        get => _showArchived;
        set
        {
            if (SetProperty(ref _showArchived, value))
                LoadCommand.Execute(null);
        }
    }

    private async Task LoadAsync()
    {
        var categories = await _categories.GetAllAsync(ShowArchived);
        Groups = BuildGroups(categories);
    }

    private async Task AddAsync()
    {
        await _dialogs.ShowDialogAsync<CategoryEditViewModel>();
    }

    private async Task AddSubcategoryAsync(CategoryDto? parent)
    {
        if (parent is null)
            return;

        await _dialogs.ShowDialogAsync<CategoryEditViewModel>(form => form.StartSubcategory(parent));
    }

    private async Task EditAsync(CategoryDto? category)
    {
        if (category is null)
            return;

        await _dialogs.ShowDialogAsync<CategoryEditViewModel>(form => form.Load(category));
    }

    private async Task ArchiveAsync(CategoryDto? category)
    {
        if (category is null)
            return;

        var message = category.ParentId is null
            ? $"Архивировать категорию «{category.Name}»? Её подкатегории тоже будут архивированы, история операций сохранится."
            : $"Архивировать подкатегорию «{category.Name}»? История операций сохранится.";

        if (!await _dialogs.ConfirmAsync("Архивация категории", message))
            return;

        await RunAsync(() => _categories.ArchiveAsync(category.Id));
    }

    private async Task DeleteAsync(CategoryDto? category)
    {
        if (category is null)
            return;

        var confirmed = await _dialogs.ConfirmAsync(
            "Удаление категории",
            $"Удалить категорию «{category.Name}»? Это действие нельзя отменить.");

        if (!confirmed)
            return;

        await RunAsync(() => _categories.DeleteAsync(category.Id));
    }

    /// <summary>Выполняет действие сервиса; нарушение правила показывается пользователю сообщением.</summary>
    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
        {
            _dialogs.ShowError(ex.Message);
        }
    }

    private static IReadOnlyList<CategoryGroup> BuildGroups(IReadOnlyList<CategoryDto> categories)
    {
        var groups = new List<CategoryGroup>();

        foreach (var kind in new[] { CategoryKind.Expense, CategoryKind.Income })
        {
            var items = new List<CategoryItem>();

            foreach (var parent in categories
                                     .Where(c => c.Kind == kind && c.ParentId is null)
                                     .OrderBy(c => c.Name))
            {
                items.Add(new CategoryItem(parent, IsSubcategory: false));

                foreach (var child in categories
                                     .Where(c => c.ParentId == parent.Id)
                                     .OrderBy(c => c.Name))
                    items.Add(new CategoryItem(child, IsSubcategory: true));
            }

            if (items.Count > 0)
                groups.Add(new CategoryGroup(kind == CategoryKind.Expense ? "Расходы" : "Доходы", items));
        }

        return groups;
    }
}