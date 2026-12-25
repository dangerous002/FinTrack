using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Application.Services;

public sealed class AssetService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger) : IAssetService
{
    public const string SaleCategoryName = "Продажа имущества";
    private const string SaleCategoryColor = "#6B8E23";
    private const int MaxNameLength = 100;

    public async Task<IReadOnlyList<AssetDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        using var unitOfWork = unitOfWorkFactory.Create();

        var assets = await unitOfWork.Assets.ListAsync(cancellationToken);
        var accounts = (await unitOfWork.Accounts.ListAsync(cancellationToken)).ToDictionary(a => a.Id);

        var active = assets
            .Where(a => a.Status != AssetStatus.Sold)
            .OrderBy(a => a.Name);

        var sold = assets
            .Where(a => a.Status == AssetStatus.Sold)
            .OrderByDescending(a => a.SaleDate)
            .ThenBy(a => a.Name);

        return active.Concat(sold).Select(a => ToDto(a, accounts)).ToList();
    }

    public async Task<AssetSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        using var unitOfWork = unitOfWorkFactory.Create();
        var assets = await unitOfWork.Assets.ListAsync(cancellationToken);

        return new AssetSummaryDto(
            assets.Sum(AssetCalculator.CurrentValue),
            assets.Count(a => a.Status != AssetStatus.Sold),
            assets.Sum(a => AssetCalculator.Profit(a) ?? 0m));
    }

    public async Task<int> CreateAsync(CreateAssetRequest request, CancellationToken cancellationToken = default)
    {
        ValidateFields(request.Name, request.PurchasePrice, request.ExtraCosts);

        var asset = new Asset
        {
            Name = request.Name.Trim(),
            Group = request.Group,
            PurchasePrice = request.PurchasePrice,
            ExtraCosts = request.ExtraCosts,
            Status = AssetStatus.InStock
        };

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            await unitOfWork.Assets.AddAsync(asset, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new AssetsChanged());
        return asset.Id;
    }

    public async Task UpdateAsync(UpdateAssetRequest request, CancellationToken cancellationToken = default)
    {
        ValidateFields(request.Name, request.PurchasePrice, request.ExtraCosts);

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var asset = await GetAssetAsync(unitOfWork, request.Id, cancellationToken);
            EnsureNotSold(asset, "Проданное имущество изменить нельзя.");

            asset.Name = request.Name.Trim();
            asset.Group = request.Group;
            asset.PurchasePrice = request.PurchasePrice;
            asset.ExtraCosts = request.ExtraCosts;

            unitOfWork.Assets.Update(asset);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new AssetsChanged());
    }

    public async Task SetForSaleAsync(int id, bool forSale, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var asset = await GetAssetAsync(unitOfWork, id, cancellationToken);
            EnsureNotSold(asset, "Статус проданного имущества изменить нельзя.");

            asset.Status = forSale ? AssetStatus.ForSale : AssetStatus.InStock;

            unitOfWork.Assets.Update(asset);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new AssetsChanged());
    }

    public async Task SellAsync(SellAssetRequest request, CancellationToken cancellationToken = default)
    {
        if (request.SalePrice <= 0m)
            throw new BusinessRuleException("Цена продажи должна быть больше нуля.");

        var categoryCreated = false;

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var asset = await GetAssetAsync(unitOfWork, request.AssetId, cancellationToken);
            EnsureNotSold(asset, "Это имущество уже продано.");

            // Те же правила, что у обычного дохода (правило 3 и архивные счета).
            var account = await unitOfWork.Accounts.GetByIdAsync(request.AccountId, cancellationToken)
                          ?? throw new NotFoundException("Счёт не найден.");

            if (account.IsArchived)
                throw new BusinessRuleException("Нельзя зачислить деньги на архивный счёт.");

            if (account.Type != AccountType.Debit)
                throw new BusinessRuleException("Деньги от продажи можно зачислить только на дебетовый счёт.");

            var income = new Transaction
            {
                Date = request.Date,
                Amount = request.SalePrice,
                Type = TransactionType.Income,
                AccountId = account.Id,
                Note = $"Продажа: {asset.Name}"
            };

            var categories = await unitOfWork.Categories.ListAsync(cancellationToken);
            var category = categories.FirstOrDefault(c =>
                c.ParentId is null
                && c.Kind == CategoryKind.Income
                && string.Equals(c.Name, SaleCategoryName, StringComparison.OrdinalIgnoreCase));

            if (category is null)
            {
                // У новой категории Id появится только при сохранении, поэтому связываем объектом.
                category = new Category { Name = SaleCategoryName, Kind = CategoryKind.Income, Color = SaleCategoryColor };
                await unitOfWork.Categories.AddAsync(category, cancellationToken);
                income.Category = category;
                categoryCreated = true;
            }
            else if (category.IsArchived)
            {
                throw new BusinessRuleException($"Категория «{SaleCategoryName}» в архиве. Верните её из архива и повторите продажу.");
            }
            else
            {
                // Существующую категорию связываем только по Id, иначе EF попробует вставить её заново.
                income.CategoryId = category.Id;
            }

            asset.Status = AssetStatus.Sold;
            asset.SalePrice = request.SalePrice;
            asset.SaleDate = request.Date;
            asset.SaleAccountId = account.Id;

            unitOfWork.Assets.Update(asset);
            await unitOfWork.Transactions.AddAsync(income, cancellationToken);

            // Одно сохранение = одна транзакция в базе: имущество, доход и категория вместе или никак.
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new AssetsChanged());
        messenger.Send(new TransactionsChanged());

        if (categoryCreated)
            messenger.Send(new CategoriesChanged());
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var asset = await GetAssetAsync(unitOfWork, id, cancellationToken);
            EnsureNotSold(asset, "Проданное имущество удалить нельзя: по нему есть доход от продажи.");

            unitOfWork.Assets.Remove(asset);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new AssetsChanged());
    }

    private static async Task<Asset> GetAssetAsync(IUnitOfWork unitOfWork, int id, CancellationToken cancellationToken)
        => await unitOfWork.Assets.GetByIdAsync(id, cancellationToken)
           ?? throw new NotFoundException("Имущество не найдено.");

    private static void EnsureNotSold(Asset asset, string message)
    {
        if (asset.Status == AssetStatus.Sold)
            throw new BusinessRuleException(message);
    }

    private static void ValidateFields(string name, decimal purchasePrice, decimal extraCosts)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Введите название имущества.");

        if (name.Trim().Length > MaxNameLength)
            throw new BusinessRuleException($"Название не должно быть длиннее {MaxNameLength} символов.");

        if (purchasePrice <= 0m)
            throw new BusinessRuleException("Закупочная цена должна быть больше нуля.");

        if (extraCosts < 0m)
            throw new BusinessRuleException("Дополнительные расходы не могут быть отрицательными.");
    }

    private static AssetDto ToDto(Asset asset, Dictionary<int, Account> accounts) => new(
        asset.Id,
        asset.Name,
        asset.Group,
        asset.PurchasePrice,
        asset.ExtraCosts,
        AssetCalculator.Cost(asset),
        asset.Status,
        asset.SalePrice,
        asset.SaleDate,
        asset.SaleAccountId,
        asset.SaleAccountId is int accountId && accounts.TryGetValue(accountId, out var account) ? account.Name : null,
        AssetCalculator.Profit(asset),
        AssetCalculator.ProfitPercent(asset));
}