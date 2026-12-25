using FinTrack.Domain.Enums;

namespace FinTrack.Application.Dto;

public sealed record CategoryDto(
    int Id,
    string Name,
    CategoryKind Kind,
    int? ParentId,
    string Color,
    bool IsArchived);

/// <summary>
/// Создание категории. Для подкатегории (ParentId задан) вид должен совпадать с видом родителя,
/// а цвет берётся у родителя.
/// </summary>
public sealed record CreateCategoryRequest(
    string Name,
    CategoryKind Kind,
    int? ParentId,
    string Color);

/// <summary>Изменение названия и цвета. Вид и родитель после создания не меняются.</summary>
public sealed record UpdateCategoryRequest(
    int Id, 
    string Name, 
    string Color);