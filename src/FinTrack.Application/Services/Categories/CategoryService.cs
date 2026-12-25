using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Application.Services;

public sealed partial class CategoryService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(
        bool includeArchived,
        CancellationToken cancellationToken = default)
    {
        using var unitOfWork = unitOfWorkFactory.Create();
        var categories = await unitOfWork.Categories.ListAsync(cancellationToken);

        return categories
            .Where(c => includeArchived || !c.IsArchived)
            .OrderBy(c => c.Name)
            .Select(ToDto)
            .ToList();
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        ValidateName(request.Name);

        Category category;
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var color = request.Color;

            if (request.ParentId is { } parentId)
            {
                var parent = await unitOfWork.Categories.GetByIdAsync(parentId, cancellationToken) ?? throw new NotFoundException("Родительская категория не найдена.");

                if (parent.ParentId is not null)
                    throw new BusinessRuleException("Подкатегория может быть только одного уровня.");

                if (parent.IsArchived)
                    throw new BusinessRuleException("Нельзя добавить подкатегорию в архивную категорию.");

                // Правило 2: вид подкатегории равен виду родителя.
                if (parent.Kind != request.Kind)
                    throw new BusinessRuleException("Вид подкатегории должен совпадать с видом родительской категории.");

                // Подкатегория наследует цвет родителя.
                color = parent.Color;
            }

            ValidateColor(color);

            category = new Category
            {
                Name = request.Name.Trim(),
                Kind = request.Kind,
                ParentId = request.ParentId,
                Color = color
            };

            await unitOfWork.Categories.AddAsync(category, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new CategoriesChanged());
        return ToDto(category);
    }

    public async Task UpdateAsync(UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        ValidateName(request.Name);
        ValidateColor(request.Color);

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var category = await GetCategoryAsync(unitOfWork, request.Id, cancellationToken);

            category.Name = request.Name.Trim();

            // Цвет задаётся только у верхнего уровня; подкатегории получают его от родителя.
            if (category.ParentId is null)
            {
                category.Color = request.Color;

                var all = await unitOfWork.Categories.ListAsync(cancellationToken);
                foreach (var child in all.Where(c => c.ParentId == category.Id))
                {
                    child.Color = request.Color;
                    unitOfWork.Categories.Update(child);
                }
            }

            unitOfWork.Categories.Update(category);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new CategoriesChanged());
    }

    public async Task ArchiveAsync(int id, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var category = await GetCategoryAsync(unitOfWork, id, cancellationToken);

            category.IsArchived = true;
            unitOfWork.Categories.Update(category);

            // Подкатегории архивируются вместе с родителем.
            var all = await unitOfWork.Categories.ListAsync(cancellationToken);
            foreach (var child in all.Where(c => c.ParentId == id))
            {
                child.IsArchived = true;
                unitOfWork.Categories.Update(child);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new CategoriesChanged());
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var category = await GetCategoryAsync(unitOfWork, id, cancellationToken);

            // Правило 8: есть операции или подкатегории — удалять нельзя, только архивировать.
            if (await unitOfWork.Categories.HasHistoryAsync(id, cancellationToken))
                throw new BusinessRuleException("Категорию нельзя удалить: по ней есть операции или у неё есть подкатегории. Архивируйте категорию.");

            unitOfWork.Categories.Remove(category);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new CategoriesChanged());
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex ColorPattern();

    private static async Task<Category> GetCategoryAsync(IUnitOfWork unitOfWork, int id,CancellationToken cancellationToken)
        => await unitOfWork.Categories.GetByIdAsync(id, cancellationToken)
           ?? throw new NotFoundException("Категория не найдена.");

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Введите название категории.");
    }

    private static void ValidateColor(string color)
    {
        if (!ColorPattern().IsMatch(color))
            throw new BusinessRuleException("Цвет задаётся в формате #RRGGBB, например #2F5FD0.");
    }

    private static CategoryDto ToDto(Category category) => new(
        category.Id,
        category.Name,
        category.Kind,
        category.ParentId,
        category.Color,
        category.IsArchived);
}