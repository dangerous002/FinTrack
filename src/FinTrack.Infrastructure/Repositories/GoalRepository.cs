using FinTrack.Application.Abstractions;
using FinTrack.Domain.Entities;
using FinTrack.Infrastructure.Persistence;

namespace FinTrack.Infrastructure.Repositories;

public class GoalRepository : EfRepository<Goal>, IGoalRepository
{
    public GoalRepository(FinTrackDbContext context) : base(context)
    {
    }
}