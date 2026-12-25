using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;

namespace FinTrack.Wpf.ViewModels;

public sealed class CategoryEditViewModel : EditViewModelBase
{
    #region Fields
    /// <summary>Цвета категорий по умолчанию (docs/design.md).</summary>
    private static readonly string[] ColorPresets = ["#2F5FD0", "#0F8B8D", "#B87400", "#7A4FD3", "#C2417A", "#3F9B4F", "#64748B"];
    private readonly ICategoryService _categories;
    private CategoryDto? _editing;
    private CategoryDto? _parent;
    private string _name = string.Empty;
    private CategoryKind _kind = CategoryKind.Expense;
    private string _selectedColor = ColorPresets[0];
    private IReadOnlyList<ColorOption> _colorOptions;
    #endregion

    #region Constructor
    public CategoryEditViewModel(ICategoryService categories)
    {
        _categories = categories;

        _colorOptions = ColorPresets.Select(color => new ColorOption(color)).ToList();
        SelectColorCommand = new RelayCommand<ColorOption>(option =>
        {
            if (option is not null)
                SelectColor(option.Value);
        });

        SelectColor(ColorPresets[0]);
    }
    #endregion

    #region Commands
    public IRelayCommand<ColorOption> SelectColorCommand { get; } 
    #endregion

    #region Properties
    public override string Title => _editing is not null ? "Изменение категории" : _parent is not null ? "Новая подкатегория" : "Новая категория";
    /// <summary>Название родителя при создании подкатегории (для подсказки в форме).</summary>
    public string? ParentName => _parent?.Name;
    public bool IsSubcategory => _parent is not null || _editing?.ParentId is not null;
    /// <summary>Вид выбирается только у новой категории верхнего уровня.</summary>
    public bool CanChooseKind => _editing is null && _parent is null;
    /// <summary>Цвет выбирается только у верхнего уровня; подкатегория наследует цвет родителя.</summary>
    public bool CanChooseColor => !IsSubcategory;

    [Required(ErrorMessage = "Введите название категории.")]
    [MaxLength(100, ErrorMessage = "Название не длиннее 100 символов.")]
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value, true);
    }

    public CategoryKind Kind
    {
        get => _kind;
        set
        {
            if (SetProperty(ref _kind, value))
            {
                OnPropertyChanged(nameof(IsExpense));
                OnPropertyChanged(nameof(IsIncome));
            }
        }
    }

    // Переключатели Расход / Доход в форме привязаны к этим свойствам.
    public bool IsExpense
    {
        get => Kind == CategoryKind.Expense;
        set
        {
            if (value)
                Kind = CategoryKind.Expense;
        }
    }

    public bool IsIncome
    {
        get => Kind == CategoryKind.Income;
        set
        {
            if (value)
                Kind = CategoryKind.Income;
        }
    }

    public string SelectedColor
    {
        get => _selectedColor;
        private set => SetProperty(ref _selectedColor, value);
    }

    public IReadOnlyList<ColorOption> ColorOptions
    {
        get => _colorOptions;
        private set => SetProperty(ref _colorOptions, value);
    }
    #endregion

    #region Methods
    /// <summary>Режим «новая подкатегория»: вид и цвет берутся у родителя.</summary>
    public void StartSubcategory(CategoryDto parent)
    {
        _parent = parent;

        Kind = parent.Kind;
        SelectColor(parent.Color);
        NotifyModeChanged();
    }

    /// <summary>Режим «изменение»: форма заполняется данными существующей категории.</summary>
    public void Load(CategoryDto category)
    {
        _editing = category;

        Name = category.Name;
        Kind = category.Kind;
        SelectColor(category.Color);
        NotifyModeChanged();
    }

    protected override async Task SaveAsync()
    {
        if (_editing is { } editing)
            await _categories.UpdateAsync(new UpdateCategoryRequest(editing.Id, Name, SelectedColor));
        else
            await _categories.CreateAsync(new CreateCategoryRequest(Name, Kind, _parent?.Id, SelectedColor));
    }

    private void SelectColor(string color)
    {
        SelectedColor = color;

        // Цвет не из палитры (например, из начальных данных) добавляется как ещё один вариант.
        if (ColorOptions.All(option => option.Value != color))
            ColorOptions = [.. ColorOptions, new ColorOption(color)];

        foreach (var option in ColorOptions)
            option.IsSelected = option.Value == color;
    }

    private void NotifyModeChanged()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(ParentName));
        OnPropertyChanged(nameof(IsSubcategory));
        OnPropertyChanged(nameof(CanChooseKind));
        OnPropertyChanged(nameof(CanChooseColor));
    } 
    #endregion
}