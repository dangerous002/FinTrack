using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public sealed class PortfolioService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger) : IPortfolioService
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory = unitOfWorkFactory;
    private readonly IMessenger _messenger = messenger;

    public Task<IReadOnlyList<PortfolioSummary>> GetSummariesAsync(bool includeArchived, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<PortfolioSummary> CreatePortfolioAsync(CreatePortfolioRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task UpdatePortfolioAsync(UpdatePortfolioRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task ArchivePortfolioAsync(int id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task DeletePortfolioAsync(int id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<PositionSummary> CreatePositionAsync(CreatePositionRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task UpdatePositionAsync(UpdatePositionRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task SetCurrentPriceAsync(int positionId, decimal price, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task ArchivePositionAsync(int id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task DeletePositionAsync(int id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}