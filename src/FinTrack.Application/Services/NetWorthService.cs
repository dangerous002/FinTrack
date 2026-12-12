using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Application.Services;

public sealed class NetWorthService(IUnitOfWorkFactory unitOfWorkFactory) : INetWorthService
{
    // Заглушка: параметр понадобится в реализации (коммит 5).
    private readonly IUnitOfWorkFactory _unitOfWorkFactory = unitOfWorkFactory;

    public Task<NetWorthDto> GetNetWorthAsync(Period period, DateOnly today, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}