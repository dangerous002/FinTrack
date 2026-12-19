using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Application.Services;

public sealed class GoalService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger) : IGoalService
{
    private const int MaxNameLength = 100;

    public async Task<IReadOnlyList<GoalProgressDto>> GetProgressAsync(
        DateOnly today,
        CancellationToken cancellationToken = default)
    {
        using var unitOfWork = unitOfWorkFactory.Create();

        var goals = await unitOfWork.Goals.ListAsync(cancellationToken);
        var accounts = (await unitOfWork.Accounts.ListAsync(cancellationToken)).ToDictionary(a => a.Id);
        var portfolios = (await unitOfWork.Portfolios.ListAsync(cancellationToken)).ToDictionary(p => p.Id);
        var positions = await unitOfWork.Positions.ListAsync(cancellationToken);
        var transactions = await unitOfWork.Transactions.ListAsync(cancellationToken);
        var deals = await unitOfWork.Deals.ListAsync(cancellationToken);

        // Сделки «из будущего» в стоимость портфеля не входят, как и будущие операции в остаток счёта.
        var dealsByPosition = deals.Where(d => d.Date <= today).ToLookup(d => d.PositionId);

        return goals
            .OrderBy(g => g.Deadline)
            .ThenBy(g => g.Name)
            .Select(goal =>
            {
                decimal current;
                string sourceName;

                if (goal.AccountId is int accountId)
                {
                    var account = accounts[accountId];
                    current = BalanceCalculator.Calculate(account, transactions, deals, today);
                    sourceName = account.Name;
                }
                else
                {
                    var portfolio = portfolios[goal.PortfolioId!.Value];
                    current = positions
                        .Where(p => p.PortfolioId == portfolio.Id)
                        .Sum(p => PositionCalculator.Calculate(p.CurrentPrice, dealsByPosition[p.Id]).Value);
                    sourceName = portfolio.Name;
                }

                var progress = GoalCalculator.Calculate(current, goal.TargetAmount, goal.Deadline, today);

                return new GoalProgressDto(
                    goal.Id,
                    goal.Name,
                    goal.TargetAmount,
                    goal.Deadline,
                    goal.AccountId,
                    goal.PortfolioId,
                    sourceName,
                    progress.Current,
                    progress.Remaining,
                    progress.Percent,
                    progress.Status,
                    progress.MonthlyContribution);
            })
            .ToList();
    }

    public async Task<int> CreateAsync(CreateGoalRequest request, CancellationToken cancellationToken = default)
    {
        ValidateFields(request.Name, request.TargetAmount);

        // Ровно одна привязка: либо счёт, либо портфель.
        if (request.AccountId is null == request.PortfolioId is null)
            throw new BusinessRuleException("Привяжите цель к счёту или к портфелю (что-то одно).");

        var goal = new Goal
        {
            Name = request.Name.Trim(),
            TargetAmount = request.TargetAmount,
            Deadline = request.Deadline,
            AccountId = request.AccountId,
            PortfolioId = request.PortfolioId
        };

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            if (request.AccountId is int accountId)
                await EnsureAccountCanBeBoundAsync(unitOfWork, accountId, cancellationToken);
            else
                await EnsurePortfolioCanBeBoundAsync(unitOfWork, request.PortfolioId!.Value, cancellationToken);

            await unitOfWork.Goals.AddAsync(goal, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new GoalsChanged());
        return goal.Id;
    }

    public async Task UpdateAsync(UpdateGoalRequest request, CancellationToken cancellationToken = default)
    {
        ValidateFields(request.Name, request.TargetAmount);

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var goal = await GetGoalAsync(unitOfWork, request.Id, cancellationToken);

            // Привязка не меняется.
            goal.Name = request.Name.Trim();
            goal.TargetAmount = request.TargetAmount;
            goal.Deadline = request.Deadline;

            unitOfWork.Goals.Update(goal);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new GoalsChanged());
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var goal = await GetGoalAsync(unitOfWork, id, cancellationToken);

            unitOfWork.Goals.Remove(goal);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new GoalsChanged());
    }

    private static async Task<Goal> GetGoalAsync(IUnitOfWork unitOfWork, int id, CancellationToken cancellationToken)
        => await unitOfWork.Goals.GetByIdAsync(id, cancellationToken)
           ?? throw new NotFoundException("Цель не найдена.");

    private static void ValidateFields(string name, decimal targetAmount)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Введите название цели.");

        if (name.Trim().Length > MaxNameLength)
            throw new BusinessRuleException($"Название цели не должно быть длиннее {MaxNameLength} символов.");

        if (targetAmount <= 0m)
            throw new BusinessRuleException("Целевая сумма должна быть больше нуля.");
    }

    private static async Task EnsureAccountCanBeBoundAsync(IUnitOfWork unitOfWork, int accountId, CancellationToken cancellationToken)
    {
        var account = await unitOfWork.Accounts.GetByIdAsync(accountId, cancellationToken)
                      ?? throw new NotFoundException("Счёт не найден.");

        if (account.IsArchived)
            throw new BusinessRuleException("Счёт в архиве: привязать к нему цель нельзя.");

        // ТЗ 4.1.6: цель привязывается к накопительному счёту или вкладу.
        if (account.Type == AccountType.Debit)
            throw new BusinessRuleException("Цель можно привязать только к накопительному счёту или вкладу.");
    }

    private static async Task EnsurePortfolioCanBeBoundAsync(IUnitOfWork unitOfWork, int portfolioId, CancellationToken cancellationToken)
    {
        var portfolio = await unitOfWork.Portfolios.GetByIdAsync(portfolioId, cancellationToken)
                        ?? throw new NotFoundException("Портфель не найден.");

        if (portfolio.IsArchived)
            throw new BusinessRuleException("Портфель в архиве: привязать к нему цель нельзя.");
    }
}