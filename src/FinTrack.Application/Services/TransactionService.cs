using CommunityToolkit.Mvvm.Messaging;
using Fintrack.Application.Dto;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public sealed class TransactionService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger) : ITransactionService
{
    // Заглушка. Параметры конструктора понадобятся в реализации 
    // пока сохраняем их в поля, иначе TreatWarningsAsErrors остановит сборку 
    private readonly IUnitOfWorkFactory _unitOfWorkFactory = unitOfWorkFactory;
    private readonly IMessenger _messenger = messenger;

    public Task<IReadOnlyList<TransactionDto>> QueryAsync(TransactionFilter filter, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<TransactionDto> CreateAsync(CreateTransactionRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task UpdateAsync(UpdateTransactionRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}