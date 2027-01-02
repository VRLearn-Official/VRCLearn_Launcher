using CommunityToolkit.Mvvm.Input;
using VRCLearn.Core.Projects;

namespace VRCLearn.App.ViewModels;

public sealed partial class ProjectsViewModel
{
    private const string Uncategorized = "uncategorized";
    private const string CategoryPrefix = "cat:";

    private string _selectedCategoryFilter = "";

    public IReadOnlyList<string> CategoryNames { get; private set; } = [];

    public IReadOnlyList<Option> CategoryFilterOptions { get; private set; } = [];

    public string SelectedCategoryFilter
    {
        get => _selectedCategoryFilter;
        set
        {
            // WPF 更换选项集合时会暂时清空选中值。
            if (value is not null)
            {
                SetCategoryFilter(value);
            }
        }
    }

    private void RefreshCategoryOptions(string filter)
    {
        var names = _service.Categories;
        if (CategoryFilterOptions.Count == 0 || !CategoryNames.SequenceEqual(names))
        {
            // 更换 ItemsSource 时，保留仍存在的选项实例，避免 WPF 清掉选择。
            var existing = CategoryFilterOptions.ToDictionary(option => option.Value);
            CategoryNames = [.. names];
            CategoryFilterOptions =
            [
                existing.GetValueOrDefault("") ?? new("", () => _localization["Projects.CategoryFilter.All"]),
                existing.GetValueOrDefault(Uncategorized) ?? new(Uncategorized, () => _localization["Projects.CategoryFilter.Uncategorized"]),
                .. CategoryNames.Select(name => existing.GetValueOrDefault(CategoryPrefix + name)
                    ?? new Option(CategoryPrefix + name, name)),
            ];
            OnPropertyChanged(nameof(CategoryNames));
            OnPropertyChanged(nameof(CategoryFilterOptions));
        }

        SetCategoryFilter(filter);
    }

    private void SetCategoryFilter(string filter)
    {
        var next = CategoryFilterOptions.FirstOrDefault(option =>
            string.Equals(option.Value, filter, StringComparison.OrdinalIgnoreCase))?.Value ?? "";

        if (SetProperty(ref _selectedCategoryFilter, next, nameof(SelectedCategoryFilter)))
        {
            RefreshFilter();
        }

        var config = _configStore.Current;
        if (config.ProjectCategoryFilter != next)
        {
            config.ProjectCategoryFilter = next;
            if (!_configStore.TrySave())
            {
                ShowStatus(_localization["Projects.CategoryFilter.SaveFailed"]);
            }
        }
    }

    private bool MatchesCategory(ProjectItemViewModel project) => SelectedCategoryFilter switch
    {
        "" => true,
        Uncategorized => project.Categories.Count == 0,
        var value => project.Categories.Contains(value[CategoryPrefix.Length..], StringComparer.OrdinalIgnoreCase),
    };

    [RelayCommand]
    private async Task Categorize(ProjectItemViewModel project)
    {
        if (_dialogs.ShowProjectCategoryManager(project.ProjectPath, project.Name) is { } draft)
        {
            await ApplyCategoryChanges(draft);
        }
    }

    private Task ApplyCategoryChanges(CategoryDraft draft)
    {
        var filter = SelectedCategoryFilter;
        if (filter.StartsWith(CategoryPrefix, StringComparison.Ordinal))
        {
            var name = draft.ResolveOriginal(filter[CategoryPrefix.Length..]);
            filter = name is null ? "" : CategoryPrefix + name;
        }

        RefreshCategoryOptions(filter);
        return ReloadAsync();
    }
}
