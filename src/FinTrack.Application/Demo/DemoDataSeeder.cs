using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;

namespace FinTrack.Application.Demo;

/// <summary>
/// Заполняет пустую базу демонстрационными данными за последние 6 месяцев.
/// Работает через прикладные сервисы, поэтому все правила домена соблюдаются.
/// </summary>
public sealed class DemoDataSeeder(
    IAccountService accountService,
    ICategoryService categoryService,
    ITransactionService transactionService,
    IPortfolioService portfolioService,
    IDealService dealService,
    IAssetService? assetService = null)
{
    private const int LargeMonthsCount = 36;
    public const int LargeOperationsCount = 10_000;

    private static readonly string[] HealthNotes = ["Аптека", "Врач", "Анализы"];

    private const int MonthsCount = 6;
    private const int RandomSeed = 2026;

    private static readonly string[] GroceryNotes = ["Пятёрочка", "Перекрёсток", "Магнит", "Рынок", "ВкусВилл"];
    private static readonly string[] CafeNotes = ["Кофе", "Обед", "Ужин с друзьями", "Пекарня"];
    private static readonly string[] TransportNotes = ["Метро", "Такси", "Автобус", "Каршеринг"];
    private static readonly string[] EntertainmentNotes = ["Кино", "Концерт", "Игра", "Подписка"];

    /// <summary>
    /// Создаёт демо-данные, если в базе ещё нет счетов. Возвращает число созданных операций
    /// (0 — базу не трогали).
    /// </summary>
    public async Task<int> SeedAsync(DateOnly today, CancellationToken cancellationToken = default)
    {
        var existing = await accountService.GetBalancesAsync(true, cancellationToken);
        if (existing.Count > 0)
            return 0;

        var (card, cash, savings, broker) = await CreateAccountsAsync(cancellationToken);

        var categories = await CreateCategoriesAsync(cancellationToken);

        var random = new Random(RandomSeed);
        var firstMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(-(MonthsCount - 1));
        var requests = new List<CreateTransactionRequest>();

        for (var i = 0; i < MonthsCount; i++)
        {
            var month = firstMonth.AddMonths(i);
            var daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);

            // Операции после «сегодня» не создаём.
            void Add(TransactionType type, int day, decimal amount, int accountId, int? categoryId, string note, int? targetAccountId = null)
            {
                var date = month.AddDays(Math.Min(day, daysInMonth) - 1);
                if (date <= today)
                    requests.Add(new CreateTransactionRequest(date, amount, type, accountId, targetAccountId, categoryId, note));
            }

            int RandomDay() => random.Next(1, daysInMonth + 1);
            decimal RandomAmount(int min, int max) => random.Next(min / 10, max / 10 + 1) * 10m;
            string Pick(string[] notes) => notes[random.Next(notes.Length)];

            Add(TransactionType.Income, 5, 85_000m, card.Id, categories.Salary, "Зарплата");
            Add(TransactionType.Transfer, 6, 10_000m, card.Id, null, "Откладываю", savings.Id);
            Add(TransactionType.Transfer, 7, 5_000m, card.Id, null, "Снял наличные", cash.Id);
            Add(TransactionType.Expense, 15, RandomAmount(4_200, 4_800), card.Id, categories.Utilities, "Коммунальные услуги");

            if (i % 2 == 1)
                Add(TransactionType.Income, 20, RandomAmount(12_000, 25_000), card.Id, categories.SideIncome, "Подработка");

            if (i % 3 == 0)
                Add(TransactionType.Expense, RandomDay(), RandomAmount(800, 4_000), card.Id, categories.Health, "Аптека");

            for (var k = 0; k < 6; k++)
                Add(TransactionType.Expense, RandomDay(), RandomAmount(400, 2_500), card.Id, categories.Groceries, Pick(GroceryNotes));

            for (var k = 0; k < 3; k++)
                Add(TransactionType.Expense, RandomDay(), RandomAmount(350, 1_500), card.Id, categories.Cafe, Pick(CafeNotes));

            for (var k = 0; k < 5; k++)
            {
                var account = k < 3 ? card.Id : cash.Id;
                Add(TransactionType.Expense, RandomDay(), RandomAmount(60, 450), account, categories.Transport, Pick(TransportNotes));
            }

            for (var k = 0; k < 2; k++)
                Add(TransactionType.Expense, RandomDay(), RandomAmount(500, 3_000), card.Id, categories.Entertainment, Pick(EntertainmentNotes));
        }

        // Одним пакетом: одна запись в базу и одно сообщение вместо сотни.
        await transactionService.CreateManyAsync(
            requests.OrderBy(r => r.Date).ToList(), cancellationToken);

        await SeedInvestmentsAsync(today, broker.Id, cancellationToken);

        await SeedAssetsAsync(today, card.Id, cancellationToken);

        return requests.Count;
    }

    /// <summary>
    /// Большой набор для проверки скорости (ТЗ 4.2: не более 1 с на экран при 10 000 операций).
    /// Как и <see cref="SeedAsync"/>, работает только на пустой базе. Возвращает число операций (не меньше
    /// регулярных; 0 — базу не трогали).
    /// </summary>
    public async Task<int> SeedLargeAsync(
        DateOnly today,
        int operationsCount = LargeOperationsCount,
        CancellationToken cancellationToken = default)
    {
        var existing = await accountService.GetBalancesAsync(true, cancellationToken);
        if (existing.Count > 0)
            return 0;

        var (card, cash, savings, broker) = await CreateAccountsAsync(cancellationToken);
        var categories = await CreateCategoriesAsync(cancellationToken);

        var random = new Random(RandomSeed);
        var firstMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(-(LargeMonthsCount - 1));
        var requests = new List<CreateTransactionRequest>(operationsCount);

        // Операции после «сегодня» не создаём.
        void Add(TransactionType type, DateOnly date, decimal amount, int accountId, int? categoryId, string note, int? targetAccountId = null)
        {
            if (date <= today)
                requests.Add(new CreateTransactionRequest(date, amount, type, accountId, targetAccountId, categoryId, note));
        }

        // Регулярные операции каждого месяца.
        for (var i = 0; i < LargeMonthsCount; i++)
        {
            var month = firstMonth.AddDays(0).AddMonths(i);
            Add(TransactionType.Income, month.AddDays(4), 160_000m, card.Id, categories.Salary, "Зарплата");
            Add(TransactionType.Transfer, month.AddDays(5), 10_000m, card.Id, null, "Откладываю", savings.Id);
            Add(TransactionType.Transfer, month.AddDays(6), 8_000m, card.Id, null, "Снял наличные", cash.Id);
            Add(TransactionType.Expense, month.AddDays(14), 4_500m, card.Id, categories.Utilities, "Коммунальные услуги");
        }

        // Остальное добираем случайными расходами; продукты в списке дважды: они встречаются чаще.
        var kinds = new (int CategoryId, string[] Notes, int Min, int Max)[]
        {
            (categories.Groceries, GroceryNotes, 100, 700),
            (categories.Groceries, GroceryNotes, 100, 700),
            (categories.Cafe, CafeNotes, 150, 600),
            (categories.Transport, TransportNotes, 40, 300),
            (categories.Entertainment, EntertainmentNotes, 200, 1_000),
            (categories.Health, HealthNotes, 100, 1_200)
        };

        var totalDays = today.DayNumber - firstMonth.DayNumber + 1;
        while (requests.Count < operationsCount)
        {
            var date = firstMonth.AddDays(random.Next(totalDays));
            var kind = kinds[random.Next(kinds.Length)];
            var amount = random.Next(kind.Min / 10, kind.Max / 10 + 1) * 10m;
            var note = kind.Notes[random.Next(kind.Notes.Length)];

            // Мелкий транспорт иногда оплачивается наличными.
            var accountId = kind.CategoryId == categories.Transport && random.Next(3) == 0 ? cash.Id : card.Id;

            Add(TransactionType.Expense, date, amount, accountId, kind.CategoryId, note);
        }

        await transactionService.CreateManyAsync(
            requests.OrderBy(r => r.Date).ToList(), cancellationToken);

        await SeedInvestmentsAsync(today, broker.Id, cancellationToken);

        await SeedAssetsAsync(today, card.Id, cancellationToken);

        return requests.Count;
    }

    /// <summary>
    /// Имущество для демонстрации: на складе, в продаже и две проданные вещи (с прибылью и с убытком).
    /// Продажа зачисляет деньги на карту, как и обычная продажа в приложении.
    /// </summary>
    private async Task SeedAssetsAsync(DateOnly today, int accountId, CancellationToken cancellationToken)
    {
        if (assetService is null)
            return;

        async Task<int> AddAsync(string name, AssetGroup group, decimal purchase, decimal extra)
            => await assetService.CreateAsync(new CreateAssetRequest(name, group, purchase, extra), cancellationToken);

        await AddAsync("Ноутбук", AssetGroup.Electronics, 95_000m, 3_000m);
        await AddAsync("Гараж", AssetGroup.RealEstate, 450_000m, 0m);

        var car = await AddAsync("Автомобиль", AssetGroup.Car, 1_200_000m, 45_000m);
        await assetService.SetForSaleAsync(car, forSale: true, cancellationToken);

        var bike = await AddAsync("Велосипед", AssetGroup.Other, 40_000m, 2_000m);
        var phone = await AddAsync("Старый телефон", AssetGroup.Electronics, 30_000m, 0m);

        // Прибыль 5 000 и убыток 8 000: на экране видны оба цвета.
        await assetService.SellAsync(new SellAssetRequest(bike, 47_000m, today.AddDays(-45), accountId), cancellationToken);
        await assetService.SellAsync(new SellAssetRequest(phone, 22_000m, today.AddDays(-20), accountId), cancellationToken);
    }

    private async Task<(AccountBalanceDto Card, AccountBalanceDto Cash, AccountBalanceDto Savings, AccountBalanceDto Broker)>
        CreateAccountsAsync(CancellationToken cancellationToken)
    {
        var card = await accountService.CreateAsync(
            new CreateAccountRequest("Карта", AccountType.Debit, 30_000m, null, null), cancellationToken);
        var cash = await accountService.CreateAsync(
            new CreateAccountRequest("Наличные", AccountType.Debit, 5_000m, null, null), cancellationToken);
        var savings = await accountService.CreateAsync(
            new CreateAccountRequest("Накопительный", AccountType.Savings, 100_000m, null, null), cancellationToken);
        var broker = await accountService.CreateAsync(
            new CreateAccountRequest("Брокерский", AccountType.Debit, 200_000m, null, null), cancellationToken);

        return (card, cash, savings, broker);
    }

    private async Task SeedInvestmentsAsync(DateOnly today, int accountId, CancellationToken cancellationToken)
    {
        var market = await portfolioService.CreatePortfolioAsync(
            new CreatePortfolioRequest("Фондовый рынок"), cancellationToken);
        var alternative = await portfolioService.CreatePortfolioAsync(
            new CreatePortfolioRequest("Альтернативные активы"), cancellationToken);

        var sber = await portfolioService.CreatePositionAsync(
            new CreatePositionRequest(market.Id, "Сбербанк", InstrumentType.Stock, 318.5m), cancellationToken);
        var bond = await portfolioService.CreatePositionAsync(
            new CreatePositionRequest(market.Id, "ОФЗ 26238", InstrumentType.Bond, 972m), cancellationToken);
        var bitcoin = await portfolioService.CreatePositionAsync(
            new CreatePositionRequest(alternative.Id, "Bitcoin", InstrumentType.Crypto, 7_100_000m), cancellationToken);
        var gold = await portfolioService.CreatePositionAsync(
            new CreatePositionRequest(alternative.Id, "Золото", InstrumentType.PreciousMetal, 8_200m), cancellationToken);

        // Сделки фиксированные (без Random): среднюю цену и прибыль легко проверить вручную.
        async Task DealAsync(int positionId, DealType type, int daysAgo, decimal quantity, decimal price)
            => await dealService.CreateAsync(
                new CreateDealRequest(positionId, accountId, today.AddDays(-daysAgo), type, quantity, price),
                cancellationToken);

        await DealAsync(sber.Id, DealType.Buy, 150, 50m, 280m);
        await DealAsync(sber.Id, DealType.Buy, 90, 30m, 295m);
        await DealAsync(sber.Id, DealType.Sell, 30, 20m, 310m);
        await DealAsync(bond.Id, DealType.Buy, 120, 20m, 960m);
        await DealAsync(bitcoin.Id, DealType.Buy, 100, 0.005m, 6_400_000m);
        await DealAsync(gold.Id, DealType.Buy, 60, 5m, 7_500m);
    }

    private async Task<DemoCategories> CreateCategoriesAsync(CancellationToken cancellationToken)
    {
        // Категории могли быть созданы раньше (например, пользователем): переиспользуем по имени.
        var all = (await categoryService.GetAllAsync(true, cancellationToken)).ToList();

        async Task<CategoryDto> Ensure(string name, CategoryKind kind, string color, int? parentId = null)
        {
            var found = all.FirstOrDefault(c => c.Name == name && c.Kind == kind && c.ParentId == parentId);
            if (found is not null)
                return found;

            var created = await categoryService.CreateAsync(
                new CreateCategoryRequest(name, kind, parentId, color), cancellationToken);
            all.Add(created);
            return created;
        }

        var food = await Ensure("Питание", CategoryKind.Expense, "#2F5FD0");
        var groceries = await Ensure("Продукты", CategoryKind.Expense, food.Color, food.Id);
        var cafe = await Ensure("Кафе", CategoryKind.Expense, food.Color, food.Id);
        var transport = await Ensure("Транспорт", CategoryKind.Expense, "#B87400");
        var utilities = await Ensure("Коммунальные", CategoryKind.Expense, "#7A4FC0");
        var entertainment = await Ensure("Развлечения", CategoryKind.Expense, "#C04F8A");
        var health = await Ensure("Здоровье", CategoryKind.Expense, "#D14B4B");
        var salary = await Ensure("Зарплата", CategoryKind.Income, "#3F9B4F");
        var sideIncome = await Ensure("Подработка", CategoryKind.Income, "#2E8C8C");

        return new DemoCategories(salary.Id, sideIncome.Id, groceries.Id, cafe.Id, transport.Id, utilities.Id, entertainment.Id, health.Id);
    }

    private sealed record DemoCategories(
        int Salary,
        int SideIncome,
        int Groceries,
        int Cafe,
        int Transport,
        int Utilities,
        int Entertainment,
        int Health);
}