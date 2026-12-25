using FinTrack.Application.Dto;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Пункт выпадающего списка категорий: подкатегория отображается как «Родитель · Подкатегория».</summary>
public sealed record CategoryOption(int Id, string Name, string Color)
{
    /// <summary>Родители по алфавиту, после каждого — его подкатегории.</summary>
    public static IReadOnlyList<CategoryOption> Build(IReadOnlyCollection<CategoryDto> categories)
    {
        var result = new List<CategoryOption>();

        foreach (var parent in categories.Where(c => c.ParentId is null).OrderBy(c => c.Name))
        {
            result.Add(new CategoryOption(parent.Id, parent.Name, parent.Color));

            foreach (var child in categories.Where(c => c.ParentId == parent.Id).OrderBy(c => c.Name))
                result.Add(new CategoryOption(child.Id, $"{parent.Name} · {child.Name}", child.Color));
        }

        return result;
    }
}