using Fintrack.Application.Dto;
using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public interface ITransactionService
{
    /// <summary>Операции по фильтру (период, счёт, категория, тип, текст), новые сверху.</summary>
    Task<IReadOnlyList<TransactionDto>> QueryAsync(TransactionFilter filter, CancellationToken cancellationToken = default);

    Task<TransactionDto> CreateAsync(CreateTransactionRequest request, CancellationToken cancellationToken = default);

    Task UpdateAsync(UpdateTransactionRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}