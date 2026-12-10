using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class CategoryEditViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly CategoryEditViewModel _viewModel;

    public CategoryEditViewModelTests()
    {
        var service = new CategoryService(_factory, new StrongReferenceMessenger());
        _viewModel = new CategoryEditViewModel(service);
    }

    [Fact]
    public async Task Save_NewCategory_CreatesExpenseCategoryWithSelectedColor()
    {
        _viewModel.Name = "Питание";
        _viewModel.SelectColorCommand.Execute(_viewModel.ColorOptions[1]);

        await _viewModel.SaveCommand.ExecuteAsync(null);

        var category = Assert.Single(_factory.Data.Categories);
        Assert.Equal(CategoryKind.Expense, category.Kind);
        Assert.Equal(_viewModel.ColorOptions[1].Value, category.Color);
    }

    [Fact]
    public async Task Save_NewIncomeCategory_CreatesIncomeCategory()
    {
        _viewModel.Name = "Зарплата";
        _viewModel.IsIncome = true;

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(CategoryKind.Income, Assert.Single(_factory.Data.Categories).Kind);
    }

    [Fact]
    public async Task Save_Subcategory_UsesParentKindAndColor()
    {
        _factory.Data.Categories.Add(new Category
        {
            Id = 1,
            Name = "Зарплата",
            Kind = CategoryKind.Income,
            Color = "#3F9B4F"
        });
        _viewModel.StartSubcategory(new CategoryDto(1, "Зарплата", CategoryKind.Income, null, "#3F9B4F", false));
        _viewModel.Name = "Премия";

        await _viewModel.SaveCommand.ExecuteAsync(null);

        var created = _factory.Data.Categories.Single(c => c.Id != 1);
        Assert.Equal(1, created.ParentId);
        Assert.Equal(CategoryKind.Income, created.Kind);
        Assert.Equal("#3F9B4F", created.Color);
    }

    [Fact]
    public void StartSubcategory_DisablesKindAndColorChoice()
    {
        _viewModel.StartSubcategory(new CategoryDto(1, "Питание", CategoryKind.Expense, null, "#2F5FD0", false));

        Assert.False(_viewModel.CanChooseKind);
        Assert.False(_viewModel.CanChooseColor);
        Assert.Equal("Питание", _viewModel.ParentName);
    }

    [Fact]
    public async Task Save_Editing_UpdatesNameAndColor()
    {
        _factory.Data.Categories.Add(new Category
        {
            Id = 5,
            Name = "Старое",
            Kind = CategoryKind.Expense,
            Color = "#2F5FD0"
        });
        _viewModel.Load(new CategoryDto(5, "Старое", CategoryKind.Expense, null, "#2F5FD0", false));
        _viewModel.Name = "Новое";

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Новое", Assert.Single(_factory.Data.Categories).Name);
        Assert.Equal("Изменение категории", _viewModel.Title);
    }

    [Fact]
    public async Task Save_EmptyName_ShowsErrorAndCreatesNothing()
    {
        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(_viewModel.HasErrors);
        Assert.Empty(_factory.Data.Categories);
    }

    [Fact]
    public void Load_ColorOutsidePalette_AddsItAsSelectedOption()
    {
        _viewModel.Load(new CategoryDto(5, "Своя", CategoryKind.Expense, null, "#123456", false));

        Assert.Equal("#123456", _viewModel.SelectedColor);
        Assert.True(_viewModel.ColorOptions.Single(o => o.Value == "#123456").IsSelected);
    }
}