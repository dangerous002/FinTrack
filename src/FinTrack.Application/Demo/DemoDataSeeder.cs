using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;

namespace FinTrack.Application.Demo;

/// <summary>
/// Заполняет пустую базу демонстрационными данными за последние 6 месяцев.
/// Работает через прикладные сервисы, поэтому все правила домена соблюдаются.
/// </summary>
public sealed class DemoDataSeeder(IAccountService accountService, ICategoryService categoryService, ITransactionService transactionService)
{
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

        var card = await accountService.CreateAsync(
            new CreateAccountRequest("Карта", AccountType.Debit, 30_000m, null, null), cancellationToken);
        var cash = await accountService.CreateAsync(
            new CreateAccountRequest("Наличные", AccountType.Debit, 5_000m, null, null), cancellationToken);
        var savings = await accountService.CreateAsync(
            new CreateAccountRequest("Накопительный", AccountType.Savings, 100_000m, null, null), cancellationToken);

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

        foreach (var request in requests.OrderBy(r => r.Date))
            await transactionService.CreateAsync(request, cancellationToken);

        return requests.Count;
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