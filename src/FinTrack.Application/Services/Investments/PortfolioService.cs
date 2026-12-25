using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Application.Factories;
using FinTrack.Application.Messages;
using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Application.Services;

public sealed class PortfolioService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger) : IPortfolioService
{
    public async Task<IReadOnlyList<PortfolioSummary>> GetSummariesAsync(
        bool includeArchived,
        CancellationToken cancellationToken = default)
    {
        using var unitOfWork = unitOfWorkFactory.Create();

        var portfolios = await unitOfWork.Portfolios.ListAsync(cancellationToken);
        var positions = await unitOfWork.Positions.ListAsync(cancellationToken);

        // Одна выборка сделок на все позиции, дальше раскладываем по позициям в памяти.
        var deals = (await unitOfWork.Deals.ListAsync(cancellationToken)).ToLookup(d => d.PositionId);

        return portfolios
            .Where(p => includeArchived || !p.IsArchived)
            .OrderBy(p => p.Name)
            .Select(portfolio =>
            {
                var own = positions
                    .Where(p => p.PortfolioId == portfolio.Id && (includeArchived || !p.IsArchived))
                    .OrderBy(p => p.Name)
                    .Select(p => ToPositionSummary(p, deals[p.Id]))
                    .ToList();

                return ToPortfolioSummary(portfolio, own);
            })
            .ToList();
    }

    public async Task<PortfolioSummary> CreatePortfolioAsync(
        CreatePortfolioRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateName(request.Name, "портфеля");

        var portfolio = new Portfolio { Name = request.Name.Trim() };

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            await unitOfWork.Portfolios.AddAsync(portfolio, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new InvestmentsChanged());
        return ToPortfolioSummary(portfolio, []);
    }

    public async Task UpdatePortfolioAsync(UpdatePortfolioRequest request, CancellationToken cancellationToken = default)
    {
        ValidateName(request.Name, "портфеля");

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var portfolio = await GetPortfolioAsync(unitOfWork, request.Id, cancellationToken);

            portfolio.Name = request.Name.Trim();

            unitOfWork.Portfolios.Update(portfolio);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new InvestmentsChanged());
    }

    public async Task ArchivePortfolioAsync(int id, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var portfolio = await GetPortfolioAsync(unitOfWork, id, cancellationToken);
            var positions = await unitOfWork.Positions.ListByPortfolioAsync(id, cancellationToken);
            var deals = (await unitOfWork.Deals.ListAsync(cancellationToken)).ToLookup(d => d.PositionId);

            // Сначала проверяем все позиции, чтобы не архивировать часть из них.
            foreach (var position in positions)
                EnsureNothingHeld(position, deals[position.Id]);

            portfolio.IsArchived = true;
            unitOfWork.Portfolios.Update(portfolio);

            foreach (var position in positions)
            {
                position.IsArchived = true;
                unitOfWork.Positions.Update(position);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new InvestmentsChanged());
    }

    public async Task DeletePortfolioAsync(int id, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var portfolio = await GetPortfolioAsync(unitOfWork, id, cancellationToken);

            // Правило 8: портфель с историей удалить нельзя, только архивировать.
            if (await unitOfWork.Portfolios.HasHistoryAsync(id, cancellationToken))
            {
                throw new BusinessRuleException(
                    "В портфеле есть позиции или к нему привязаны цели, поэтому его нельзя удалить. Архивируйте портфель.");
            }

            unitOfWork.Portfolios.Remove(portfolio);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new InvestmentsChanged());
    }

    public async Task<PositionSummary> CreatePositionAsync(
        CreatePositionRequest request,
        CancellationToken cancellationToken = default)
    {
        Position position;

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var portfolio = await GetPortfolioAsync(unitOfWork, request.PortfolioId, cancellationToken);

            if (portfolio.IsArchived)
                throw new BusinessRuleException("Портфель в архиве: новые позиции в нём создать нельзя.");

            position = PositionFactory.Create(portfolio.Id, request.Name, request.InstrumentType, request.CurrentPrice);

            await unitOfWork.Positions.AddAsync(position, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new InvestmentsChanged());
        return ToPositionSummary(position, []);
    }

    public async Task UpdatePositionAsync(UpdatePositionRequest request, CancellationToken cancellationToken = default)
    {
        ValidateName(request.Name, "позиции");

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var position = await GetPositionAsync(unitOfWork, request.Id, cancellationToken);

            // Тип инструмента и цена здесь не меняются: цена вводится отдельным действием.
            position.Name = request.Name.Trim();

            unitOfWork.Positions.Update(position);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new InvestmentsChanged());
    }

    public async Task SetCurrentPriceAsync(int positionId, decimal price, CancellationToken cancellationToken = default)
    {
        if (price <= 0m)
            throw new BusinessRuleException("Цена должна быть больше нуля.");

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var position = await GetPositionAsync(unitOfWork, positionId, cancellationToken);

            position.CurrentPrice = price;

            unitOfWork.Positions.Update(position);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new InvestmentsChanged());
    }

    public async Task ArchivePositionAsync(int id, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var position = await GetPositionAsync(unitOfWork, id, cancellationToken);
            var deals = await unitOfWork.Deals.ListByPositionAsync(id, cancellationToken);

            EnsureNothingHeld(position, deals);

            position.IsArchived = true;

            unitOfWork.Positions.Update(position);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new InvestmentsChanged());
    }

    public async Task DeletePositionAsync(int id, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var position = await GetPositionAsync(unitOfWork, id, cancellationToken);

            // Правило 8: позицию со сделками удалить нельзя, только архивировать.
            if (await unitOfWork.Positions.HasHistoryAsync(id, cancellationToken))
            {
                throw new BusinessRuleException(
                    "По позиции есть сделки, поэтому её нельзя удалить. Архивируйте позицию.");
            }

            unitOfWork.Positions.Remove(position);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new InvestmentsChanged());
    }

    private static async Task<Portfolio> GetPortfolioAsync(
        IUnitOfWork unitOfWork,
        int id,
        CancellationToken cancellationToken)
        => await unitOfWork.Portfolios.GetByIdAsync(id, cancellationToken)
           ?? throw new NotFoundException("Портфель не найден.");

    private static async Task<Position> GetPositionAsync(
        IUnitOfWork unitOfWork,
        int id,
        CancellationToken cancellationToken)
        => await unitOfWork.Positions.GetByIdAsync(id, cancellationToken)
           ?? throw new NotFoundException("Позиция не найдена.");

    private static void ValidateName(string name, string what)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException($"Введите название {what}.");
    }

    /// <summary>Позицию с остатком архивировать нельзя: её стоимость пропала бы из портфеля и капитала.</summary>
    private static void EnsureNothingHeld(Position position, IEnumerable<Deal> deals)
    {
        if (PositionCalculator.GetQuantity(deals) > 0m)
        {
            throw new BusinessRuleException(
                $"В позиции «{position.Name}» есть остаток: сначала продайте его, затем архивируйте.");
        }
    }

    private static PositionSummary ToPositionSummary(Position position, IEnumerable<Deal> deals)
    {
        var stats = PositionCalculator.Calculate(position.CurrentPrice, deals);

        return new PositionSummary(
            position.Id,
            position.PortfolioId,
            position.Name,
            position.InstrumentType,
            stats.Quantity,
            stats.AveragePrice,
            stats.Invested,
            position.CurrentPrice,
            stats.Value,
            stats.Profit,
            stats.ProfitPercent,
            position.IsArchived);
    }

    private static PortfolioSummary ToPortfolioSummary(Portfolio portfolio, IReadOnlyList<PositionSummary> positions)
    {
        var invested = positions.Sum(p => p.Invested);
        var value = positions.Sum(p => p.Value);
        var profit = value - invested;
        decimal? profitPercent = invested > 0m ? profit / invested * 100m : null;

        return new PortfolioSummary(
            portfolio.Id,
            portfolio.Name,
            invested,
            value,
            profit,
            profitPercent,
            portfolio.IsArchived,
            positions);
    }
}