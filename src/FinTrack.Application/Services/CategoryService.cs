using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public sealed class CategoryService : ICategoryService
{
    public CategoryService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger)
    {
    }

    public Task<IReadOnlyList<CategoryDto>> GetAllAsync(bool includeArchived, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task UpdateAsync(UpdateCategoryRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task ArchiveAsync(int id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}