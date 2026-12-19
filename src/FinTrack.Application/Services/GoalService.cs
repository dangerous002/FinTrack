using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public sealed class GoalService : IGoalService
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private readonly IMessenger _messenger;

    public GoalService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
        _messenger = messenger;
    }

    public Task<IReadOnlyList<GoalProgressDto>> GetProgressAsync(DateOnly today, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<int> CreateAsync(CreateGoalRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task UpdateAsync(UpdateGoalRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}