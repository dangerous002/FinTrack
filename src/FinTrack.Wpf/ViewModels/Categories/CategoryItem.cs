using FinTrack.Application.Dto;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Строка списка категорий: сама категория и признак подкатегории (для отступа).</summary>
public sealed record CategoryItem(CategoryDto Category, bool IsSubcategory);

/// <summary>Группа списка: «Расходы» или «Доходы».</summary>
public sealed record CategoryGroup(string Title, IReadOnlyList<CategoryItem> Items);