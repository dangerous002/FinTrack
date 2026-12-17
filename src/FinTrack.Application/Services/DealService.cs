using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Application.Services;

public sealed class DealService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger) : IDealService
{
    public async Task<DealDto> CreateAsync(CreateDealRequest request, CancellationToken cancellationToken = default)
    {
        Deal deal;
        string accountName;

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var position = await unitOfWork.Positions.GetByIdAsync(request.PositionId, cancellationToken)
                           ?? throw new NotFoundException("Позиция не найдена.");
            var account = await unitOfWork.Accounts.GetByIdAsync(request.AccountId, cancellationToken)
                          ?? throw new NotFoundException("Счёт не найден.");

            if (position.IsArchived)
                throw new BusinessRuleException("Позиция в архиве: новые сделки по ней записать нельзя.");

            if (account.IsArchived)
                throw new BusinessRuleException("Счёт в архиве: сделки по нему записать нельзя.");

            deal = new Deal
            {
                PositionId = position.Id,
                AccountId = account.Id,
                Date = request.Date,
                Type = request.Type,
                Quantity = request.Quantity,
                Price = request.Price
            };

            // Правило 1 и дробность количества по типу инструмента.
            deal.EnsureValid(position.InstrumentType);

            // Правило 6: продать можно не больше, чем есть. Новая сделка в списке ещё не учтена.
            if (deal.Type == DealType.Sell)
            {
                var existing = await unitOfWork.Deals.ListByPositionAsync(position.Id, cancellationToken);
                var held = PositionCalculator.GetQuantity(existing);

                if (deal.Quantity > held)
                {
                    throw new BusinessRuleException(
                        $"В позиции «{position.Name}» только {held:0.########}: продать {deal.Quantity:0.########} нельзя.");
                }
            }

            // Правило 7: сделка одной записью меняет и количество в позиции, и остаток счёта (оба вычисляются),
            // поэтому один SaveChangesAsync сохраняет всё вместе или не сохраняет ничего.
            await unitOfWork.Deals.AddAsync(deal, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            accountName = account.Name;
        }

        // Сообщения отправляются только после успешного сохранения.
        messenger.Send(new InvestmentsChanged());
        messenger.Send(new AccountsChanged());

        return ToDto(deal, accountName);
    }

    public async Task<IReadOnlyList<DealDto>> ListByPositionAsync(int positionId, CancellationToken cancellationToken = default)
    {
        using var unitOfWork = unitOfWorkFactory.Create();

        var deals = await unitOfWork.Deals.ListByPositionAsync(positionId, cancellationToken);
        var accounts = (await unitOfWork.Accounts.ListAsync(cancellationToken)).ToDictionary(a => a.Id, a => a.Name);

        return deals
            .OrderByDescending(d => d.Date)
            .ThenByDescending(d => d.Id)
            .Select(d => ToDto(d, accounts.TryGetValue(d.AccountId, out var name) ? name : string.Empty))
            .ToList();
    }

    private static DealDto ToDto(Deal deal, string accountName) => new(
        deal.Id,
        deal.PositionId,
        deal.AccountId,
        accountName,
        deal.Date,
        deal.Type,
        deal.Quantity,
        deal.Price);
}