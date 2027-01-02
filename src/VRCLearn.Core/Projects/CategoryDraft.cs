using VRCLearn.Core.Vpm;

namespace VRCLearn.Core.Projects;

public enum CategoryNameStatus
{
    Ok,
    Empty,
    Reserved,
    Duplicate,
    NotFound,
}

/// <summary>一个弹窗只编辑一份草稿。通过原名跟踪分类，删除后再建同名分类不会继承原归属。</summary>
public sealed class CategoryDraft
{
    private sealed class Category(string name, string? originalName)
    {
        public string Name { get; set; } = name;
        public string? OriginalName { get; } = originalName;
        public bool Selected { get; set; }
    }

    private static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

    // 对应三份语言资源中的 Projects.CategoryFilter.All 和 Uncategorized。
    private static readonly HashSet<string> Reserved = new(Comparer)
    {
        "全部", "未分类", "未分類", "All", "Uncategorized",
    };

    private readonly List<Category> _categories;
    private readonly Dictionary<string, HashSet<string>> _originalAssignments;

    internal CategoryDraft(LauncherSettings settings, string projectPath)
    {
        TargetPath = projectPath;
        _categories = [.. settings.ProjectCategories.Select(name => new Category(name, name))];
        _originalAssignments = settings.ProjectCategoryAssignments.ToDictionary(
            pair => pair.Key, pair => pair.Value.ToHashSet(Comparer), Comparer);
        if (_originalAssignments.TryGetValue(TargetPath, out var selected))
        {
            SetTargetCategories(selected);
        }
    }

    public string TargetPath { get; }

    public IReadOnlyList<string> Categories => [.. _categories.Select(category => category.Name)];

    public IReadOnlyList<string> TargetCategories =>
        [.. _categories.Where(category => category.Selected).Select(category => category.Name)];

    internal static bool IsReserved(string name) => Reserved.Contains(name);

    private Category? Find(string name) =>
        _categories.Find(category => Comparer.Equals(category.Name, name.Trim()));

    public CategoryNameStatus ValidateName(string name, string? originalName = null)
    {
        if (originalName is not null && Find(originalName) is null)
        {
            return CategoryNameStatus.NotFound;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return CategoryNameStatus.Empty;
        }

        name = name.Trim();
        if (IsReserved(name))
        {
            return CategoryNameStatus.Reserved;
        }

        return !Comparer.Equals(name, originalName?.Trim()) && Find(name) is not null
            ? CategoryNameStatus.Duplicate
            : CategoryNameStatus.Ok;
    }

    public CategoryNameStatus Add(string name)
    {
        var status = ValidateName(name);
        if (status == CategoryNameStatus.Ok)
        {
            _categories.Add(new Category(name.Trim(), null) { Selected = true });
        }

        return status;
    }

    public CategoryNameStatus Rename(string oldName, string newName)
    {
        var status = ValidateName(newName, oldName);
        if (status == CategoryNameStatus.Ok)
        {
            Find(oldName)!.Name = newName.Trim();
        }

        return status;
    }

    public CategoryNameStatus Remove(string name)
    {
        if (Find(name) is not { } category)
        {
            return CategoryNameStatus.NotFound;
        }

        _categories.Remove(category);
        return CategoryNameStatus.Ok;
    }

    public void SetTargetCategories(IEnumerable<string> names)
    {
        var selected = names.Select(name => name.Trim()).ToHashSet(Comparer);
        foreach (var category in _categories)
        {
            category.Selected = selected.Contains(category.Name);
        }
    }

    public IReadOnlyList<string> CategoriesOf(string path)
    {
        if (Comparer.Equals(path, TargetPath))
        {
            return TargetCategories;
        }

        return _originalAssignments.TryGetValue(path, out var selected) ? MapCategories(selected) : [];
    }

    private List<string> MapCategories(HashSet<string> selected) =>
        [.. _categories
            .Where(category => category.OriginalName is { } name && selected.Contains(name))
            .Select(category => category.Name)];

    public string? ResolveOriginal(string originalName) =>
        _categories.Find(category => Comparer.Equals(category.OriginalName, originalName.Trim()))?.Name;

    // 其他项目只需跟随分类的改名和删除。按提交时的路径和归属套用，避免写回已经移除或改名的旧路径。
    internal Dictionary<string, List<string>> BuildAssignments(LauncherSettings settings)
    {
        var result = new Dictionary<string, List<string>>(Comparer);
        foreach (var path in settings.UserProjects)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                continue;
            }

            if (Comparer.Equals(path, TargetPath))
            {
                if (TargetCategories is { Count: > 0 } selected)
                {
                    result[path] = [.. selected];
                }
            }
            else if (settings.ProjectCategoryAssignments.TryGetValue(path, out var names))
            {
                var updated = MapCategories(names.ToHashSet(Comparer));
                if (updated.Count > 0)
                {
                    result[path] = updated;
                }
            }
        }

        return result;
    }
}
