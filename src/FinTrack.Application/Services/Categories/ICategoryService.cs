using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public interface ICategoryService
{
    /// <summary>Все категории плоским списком (дерево строит вызывающий по ParentId).</summary>
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(bool includeArchived, CancellationToken cancellationToken = default);

    Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);

    Task UpdateAsync(UpdateCategoryRequest request, CancellationToken cancellationToken = default);

    /// <summary>Скрывает категорию вместе с её подкатегориями, история сохраняется (правило 8).</summary>
    Task ArchiveAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Удаляет категорию. Если есть операции или подкатегории, бросает BusinessRuleException (правило 8).</summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}