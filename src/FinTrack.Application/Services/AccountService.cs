using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public sealed class AccountService : IAccountService
{
    public AccountService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger)
    {
    }

    public Task<IReadOnlyList<AccountBalanceDto>> GetBalancesAsync(bool includeArchived, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<AccountBalanceDto> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task UpdateAsync(UpdateAccountRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task ArchiveAsync(int id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}