using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;

namespace FinTrack.Infrastructure.Seed;

public static class DefaultCategories
{
    public static IReadOnlyList<Category> Create()
    {
        var result = new List<Category>();

        AddGroup(result, "Питание", CategoryKind.Expense, "#2F5FD0", "Продукты", "Кафе и рестораны");
        AddGroup(result, "Жильё", CategoryKind.Expense, "#0F8B8D", "Аренда", "Коммунальные услуги", "Связь и интернет");
        AddGroup(result, "Транспорт", CategoryKind.Expense, "#B87400", "Общественный транспорт", "Такси", "Топливо");
        AddGroup(result, "Развлечения", CategoryKind.Expense, "#7A4FD3", "Кино и события", "Подписки");
        AddGroup(result, "Здоровье", CategoryKind.Expense, "#C2417A", "Аптека", "Врачи");
        AddGroup(result, "Прочее", CategoryKind.Expense, "#64748B");

        AddGroup(result, "Зарплата", CategoryKind.Income, "#3F9B4F");
        AddGroup(result, "Подработка", CategoryKind.Income, "#3F9B4F");
        AddGroup(result, "Проценты и дивиденды", CategoryKind.Income, "#3F9B4F");
        AddGroup(result, "Прочие доходы", CategoryKind.Income, "#3F9B4F");

        return result;
    }

    private static void AddGroup(
        List<Category> result,
        string name,
        CategoryKind kind,
        string color,
        params string[] children)
    {
        var parent = new Category { Name = name, Kind = kind, Color = color };
        result.Add(parent);

        foreach (var child in children)
        {
            result.Add(new Category { Name = child, Kind = kind, Color = color, Parent = parent });
        }
    }
}