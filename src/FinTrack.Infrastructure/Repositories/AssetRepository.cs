using FinTrack.Application.Abstractions;
using FinTrack.Domain.Entities;
using FinTrack.Infrastructure.Persistence;

namespace FinTrack.Infrastructure.Repositories;

public class AssetRepository : EfRepository<Asset>, IAssetRepository
{
    public AssetRepository(FinTrackDbContext context) : base(context)
    {
    }
}