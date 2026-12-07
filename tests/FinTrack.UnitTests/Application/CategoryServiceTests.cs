using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Application;

// Правило 2 (вид подкатегории = виду родителя) и правило 8 (архив вместо удаления).
public class CategoryServiceTests
{
    private const string Blue = "#2F5FD0";
    private const string Orange = "#B87400";

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly CategoryService _service;

    public CategoryServiceTests()
    {
        _service = new CategoryService(_factory, _messenger);
    }

    [Fact]
    public async Task CreateAsync_TopLevelCategory_AddsCategoryAndSendsMessage()
    {
        var received = 0;
        _messenger.Register<CategoriesChanged>(new object(), (_, _) => received++);

        var created = await _service.CreateAsync(
            new CreateCategoryRequest("Питание", CategoryKind.Expense, null, Blue));

        Assert.Equal("Питание", Assert.Single(_factory.Data.Categories).Name);
        Assert.Null(created.ParentId);
        Assert.Equal(1, received);
    }

    [Fact]
    public async Task CreateAsync_Subcategory_InheritsParentColor()
    {
        AddCategory(1, "Питание", CategoryKind.Expense, color: Blue);

        var created = await _service.CreateAsync(
            new CreateCategoryRequest("Продукты", CategoryKind.Expense, 1, Orange));

        Assert.Equal(1, created.ParentId);
        Assert.Equal(Blue, created.Color);
    }

    [Fact]
    public async Task CreateAsync_SubcategoryWithOtherKindThanParent_ThrowsBusinessRuleException()
    {
        AddCategory(1, "Питание", CategoryKind.Expense);

        var request = new CreateCategoryRequest("Подарки", CategoryKind.Income, 1, Blue);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_SubcategoryOfSubcategory_ThrowsBusinessRuleException()
    {
        AddCategory(1, "Питание", CategoryKind.Expense);
        AddCategory(2, "Продукты", CategoryKind.Expense, parentId: 1);

        var request = new CreateCategoryRequest("Овощи", CategoryKind.Expense, 2, Blue);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_UnknownParent_ThrowsNotFoundException()
    {
        var request = new CreateCategoryRequest("Продукты", CategoryKind.Expense, 99, Blue);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(request));
    }

    [Theory]
    [InlineData("")]
    [InlineData("red")]
    [InlineData("#12345")]
    [InlineData("2F5FD0")]
    public async Task CreateAsync_InvalidColor_ThrowsBusinessRuleException(string color)
    {
        var request = new CreateCategoryRequest("Питание", CategoryKind.Expense, null, color);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_EmptyName_ThrowsBusinessRuleException()
    {
        var request = new CreateCategoryRequest("  ", CategoryKind.Expense, null, Blue);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(request));
    }

    [Fact]
    public async Task UpdateAsync_TopLevelColor_UpdatesSubcategoryColors()
    {
        AddCategory(1, "Питание", CategoryKind.Expense, color: Blue);
        AddCategory(2, "Продукты", CategoryKind.Expense, parentId: 1, color: Blue);

        await _service.UpdateAsync(new UpdateCategoryRequest(1, "Еда", Orange));

        Assert.All(_factory.Data.Categories, c => Assert.Equal(Orange, c.Color));
        Assert.Equal("Еда", _factory.Data.Categories.Single(c => c.Id == 1).Name);
    }

    [Fact]
    public async Task ArchiveAsync_Parent_ArchivesSubcategoriesToo()
    {
        AddCategory(1, "Питание", CategoryKind.Expense);
        AddCategory(2, "Продукты", CategoryKind.Expense, parentId: 1);
        AddCategory(3, "Транспорт", CategoryKind.Expense);

        await _service.ArchiveAsync(1);

        Assert.True(_factory.Data.Categories.Single(c => c.Id == 1).IsArchived);
        Assert.True(_factory.Data.Categories.Single(c => c.Id == 2).IsArchived);
        Assert.False(_factory.Data.Categories.Single(c => c.Id == 3).IsArchived);
    }

    [Fact]
    public async Task DeleteAsync_CategoryWithTransactions_ThrowsAndKeepsCategory()
    {
        AddCategory(1, "Питание", CategoryKind.Expense);
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = 1,
            Date = new DateOnly(2026, 11, 20),
            Type = TransactionType.Expense,
            Amount = 100m,
            AccountId = 1,
            CategoryId = 1
        });

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.DeleteAsync(1));

        Assert.Single(_factory.Data.Categories);
    }

    [Fact]
    public async Task DeleteAsync_CategoryWithSubcategories_ThrowsAndKeepsCategories()
    {
        AddCategory(1, "Питание", CategoryKind.Expense);
        AddCategory(2, "Продукты", CategoryKind.Expense, parentId: 1);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.DeleteAsync(1));

        Assert.Equal(2, _factory.Data.Categories.Count);
    }

    [Fact]
    public async Task DeleteAsync_UnusedCategory_RemovesCategory()
    {
        AddCategory(1, "Питание", CategoryKind.Expense);

        await _service.DeleteAsync(1);

        Assert.Empty(_factory.Data.Categories);
    }

    [Fact]
    public async Task GetAllAsync_ByDefault_ExcludesArchivedCategories()
    {
        AddCategory(1, "Питание", CategoryKind.Expense);
        AddCategory(2, "Старая", CategoryKind.Expense, archived: true);

        var categories = await _service.GetAllAsync(includeArchived: false);

        Assert.Equal([1], categories.Select(c => c.Id));
    }

    private void AddCategory(
        int id,
        string name,
        CategoryKind kind,
        int? parentId = null,
        string color = Blue,
        bool archived = false)
    {
        _factory.Data.Categories.Add(new Category
        {
            Id = id,
            Name = name,
            Kind = kind,
            ParentId = parentId,
            Color = color,
            IsArchived = archived
        });
    }
}