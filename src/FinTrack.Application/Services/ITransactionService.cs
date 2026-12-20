using FinTrack.Application.Dto;

namespace FinTrack.Application.Services;

public interface ITransactionService
{
    /// <summary>Операции по фильтру (период, счёт, категория, тип, текст), новые сверху.</summary>
    Task<IReadOnlyList<TransactionDto>> QueryAsync(TransactionFilter filter, CancellationToken cancellationToken = default);

    Task<TransactionDto> CreateAsync(CreateTransactionRequest request, CancellationToken cancellationToken = default);

    Task UpdateAsync(UpdateTransactionRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Создаёт несколько операций за одно сохранение: проверяются все, сохраняются все или ни одна.
    /// Возвращает число созданных операций; сообщение об изменении отправляется один раз.
    /// </summary>
    Task<int> CreateManyAsync(IReadOnlyList<CreateTransactionRequest> requests, CancellationToken cancellationToken = default);
}