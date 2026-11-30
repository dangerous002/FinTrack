using FinTrack.Application.Abstractions;
using FinTrack.Domain.Entities;
using FinTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Infrastructure.Repositories;

public class CategoryRepository : EfRepository<Category>, ICategoryRepository
{
    public CategoryRepository(FinTrackDbContext context) : base(context)
    {
    }

    public async Task<bool> HasHistoryAsync(int categoryId, CancellationToken cancellationToken = default)
        => await Context.Transactions.AnyAsync(t => t.CategoryId == categoryId, cancellationToken)
           || await Context.Categories.AnyAsync(c => c.ParentId == categoryId, cancellationToken);
}