using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class CategoriesViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly FakeDialogService _dialogs = new();

    [Fact]
    public void Constructor_GroupsByKindAndPlacesSubcategoriesAfterParent()
    {
        AddCategory(1, "Питание", CategoryKind.Expense);
        AddCategory(2, "Продукты", CategoryKind.Expense, parentId: 1);
        AddCategory(3, "Зарплата", CategoryKind.Income);

        var viewModel = CreateViewModel();

        Assert.Equal(["Расходы", "Доходы"], viewModel.Groups.Select(g => g.Title));
        var expenses = viewModel.Groups[0].Items;
        Assert.Equal(["Питание", "Продукты"], expenses.Select(i => i.Category.Name));
        Assert.Equal([false, true], expenses.Select(i => i.IsSubcategory));
    }

    [Fact]
    public async Task AddCommand_OpensCategoryForm()
    {
        var viewModel = CreateViewModel();

        await viewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal([typeof(CategoryEditViewModel)], _dialogs.ShownDialogs);
    }

    [Fact]
    public async Task AddSubcategoryCommand_OpensCategoryForm()
    {
        AddCategory(1, "Питание", CategoryKind.Expense);
        var viewModel = CreateViewModel();

        await viewModel.AddSubcategoryCommand.ExecuteAsync(viewModel.Groups[0].Items[0].Category);

        Assert.Equal([typeof(CategoryEditViewModel)], _dialogs.ShownDialogs);
    }

    [Fact]
    public void CategoriesChangedMessage_ReloadsList()
    {
        AddCategory(1, "Питание", CategoryKind.Expense);
        var viewModel = CreateViewModel();
        AddCategory(2, "Транспорт", CategoryKind.Expense);

        _messenger.Send(new CategoriesChanged());

        Assert.Equal(2, viewModel.Groups.Sum(g => g.Items.Count));
    }

    [Fact]
    public async Task DeleteCommand_CategoryWithTransactions_ShowsErrorAndKeepsCategory()
    {
        AddCategory(1, "Питание", CategoryKind.Expense);
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = 1,
            Date = new DateOnly(2026, 11, 20),
            Type = TransactionType.Expense,
            Amount = 10m,
            AccountId = 1,
            CategoryId = 1
        });
        var viewModel = CreateViewModel();

        await viewModel.DeleteCommand.ExecuteAsync(viewModel.Groups[0].Items[0].Category);

        Assert.Single(_dialogs.Errors);
        Assert.Single(_factory.Data.Categories);
    }

    [Fact]
    public async Task ArchiveCommand_Confirmed_ArchivesCategory()
    {
        AddCategory(1, "Питание", CategoryKind.Expense);
        var viewModel = CreateViewModel();

        await viewModel.ArchiveCommand.ExecuteAsync(viewModel.Groups[0].Items[0].Category);

        Assert.True(Assert.Single(_factory.Data.Categories).IsArchived);
    }

    private CategoriesViewModel CreateViewModel()
        => new(new CategoryService(_factory, _messenger), _dialogs, _messenger);

    private void AddCategory(int id, string name, CategoryKind kind, int? parentId = null)
    {
        _factory.Data.Categories.Add(new Category
        {
            Id = id,
            Name = name,
            Kind = kind,
            ParentId = parentId,
            Color = "#2F5FD0"
        });
    }
}