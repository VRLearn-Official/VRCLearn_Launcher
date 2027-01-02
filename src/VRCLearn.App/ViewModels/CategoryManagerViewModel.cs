using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VRCLearn.App.Services;
using VRCLearn.Core.Projects;

namespace VRCLearn.App.ViewModels;

public sealed partial class CategoryManagerViewModel : ObservableObject
{
    private readonly ProjectService _service;
    private readonly DialogService _dialogs;
    private readonly LocalizationService _localization;

    public CategoryManagerViewModel(
        ProjectService service,
        string projectPath,
        string projectName,
        DialogService dialogs,
        LocalizationService localization)
    {
        _service = service;
        _dialogs = dialogs;
        _localization = localization;
        Draft = service.CreateCategoryDraft(projectPath);
        ProjectName = projectName;
        RefreshChoices();
    }

    public CategoryDraft Draft { get; }
    public string ProjectPath => Draft.TargetPath;
    public string ProjectName { get; }
    public string ProjectSection => _localization.Format("Projects.Categories.ProjectSection", ProjectName);
    public IReadOnlyList<TagChoice> Choices { get; private set; } = [];
    public bool HasCategories => Choices.Count > 0;

    [ObservableProperty]
    private string _newCategory = "";

    [ObservableProperty]
    private string? _nameError;

    [ObservableProperty]
    private string? _status;

    partial void OnNewCategoryChanged(string value) => NameError = null;

    [RelayCommand]
    private void AddCategory()
    {
        if (ApplyChange(Draft.Add(NewCategory)))
        {
            NewCategory = "";
        }
    }

    [RelayCommand]
    private void RenameCategory(string name)
    {
        var newName = _dialogs.ShowRename(
            _localization["Projects.Categories.RenameTitle"],
            name,
            _localization["Projects.Categories.Rename"],
            value => NameMessage(Draft.ValidateName(value, name)));

        if (newName is not null && newName != name)
        {
            ApplyRename(name, newName);
        }
    }

    [RelayCommand]
    private void RemoveCategory(string name)
    {
        if (_dialogs.ShowConfirm(
                _localization["Projects.Categories.DeleteTitle"],
                _localization.Format("Projects.Categories.DeleteMessage", name),
                _localization["Projects.Categories.DeleteConfirm"],
                danger: true))
        {
            ApplyRemoval(name);
        }
    }

    public bool ApplyRename(string name, string newName) => ApplyChange(Draft.Rename(name, newName));

    public bool ApplyRemoval(string name) => ApplyChange(Draft.Remove(name));

    private bool ApplyChange(CategoryNameStatus result)
    {
        NameError = NameMessage(result);
        if (result != CategoryNameStatus.Ok) return false;

        RefreshChoices();
        return true;
    }

    private string? NameMessage(CategoryNameStatus result) => result switch
    {
        CategoryNameStatus.Empty => _localization["Projects.Categories.NameEmpty"],
        CategoryNameStatus.Duplicate => _localization["Projects.Categories.Exists"],
        CategoryNameStatus.Reserved => _localization["Projects.Categories.ReservedName"],
        _ => null,
    };

    private void RefreshChoices()
    {
        var selected = Draft.TargetCategories.ToHashSet(StringComparer.OrdinalIgnoreCase);
        Choices = [.. Draft.Categories.Select(name => new TagChoice(name, selected.Contains(name)))];

        foreach (var choice in Choices)
        {
            choice.PropertyChanged += (_, _) => Draft.SetTargetCategories(
                Choices.Where(x => x.IsSelected).Select(x => x.Name));
        }

        OnPropertyChanged(nameof(Choices));
        OnPropertyChanged(nameof(HasCategories));
    }

    public bool Commit()
    {
        var saved = _service.SaveCategories(Draft);
        Status = saved ? null : _localization["Projects.Categories.SaveFailed"];
        return saved;
    }
}
