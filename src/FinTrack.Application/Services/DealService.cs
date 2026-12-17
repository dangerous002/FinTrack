using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public sealed class DealService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger) : IDealService
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory = unitOfWorkFactory;
    private readonly IMessenger _messenger = messenger;

    public Task<DealDto> CreateAsync(CreateDealRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<IReadOnlyList<DealDto>> ListByPositionAsync(int positionId, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}