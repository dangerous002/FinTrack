using FinTrack.Domain.Entities;

namespace FinTrack.Application.Abstractions;

public interface ICategoryRepository : IRepository<Category>
{
    /// <summary>Есть ли операции или подкатегории (правило 8).</summary>
    Task<bool> HasHistoryAsync(int categoryId, CancellationToken cancellationToken = default);
}