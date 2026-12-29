using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using VRCLearn.App.Services;
using VRCLearn.Core.Configuration;
using VRCLearn.Core.Projects;
using VRCLearn.Core.Resources;
using VRCLearn.Core.Text;
using VRCLearn.Core.Unity;
using VRCLearn.Infrastructure.Shell;

namespace VRCLearn.App.ViewModels;

public sealed record ProjectChoice(
    string Path,
    string Name,
    bool IsUsable,
    bool IsRunning = false,
    bool AllowRunning = false)
{
    public bool IsSelectable => IsUsable && (AllowRunning || !IsRunning);
}

public sealed partial class ResourcesViewModel : PageViewModelBase, IPageViewModel
{
    private const int SearchDelayMilliseconds = 250;

    private readonly IResourceStore _store;
    private readonly ProjectService _projects;
    private readonly UnityProjectOpener _opener;
    private readonly DialogService _dialogs;
    private readonly LocalizationService _localization;
    private readonly ProgressService _progress;
    private readonly ILogger<ResourcesViewModel> _logger;
    private readonly HashSet<string> _selectedTags = new(StringComparer.OrdinalIgnoreCase);
    private readonly TransientAction _search;

    private IReadOnlyList<ResourceItemViewModel> _all = [];

    public ResourcesViewModel(
        IResourceStore store,
        ProjectService projects,
        UnityProjectOpener opener,
        DialogService dialogs,
        LocalizationService localization,
        ProgressService progress,
        ToastService toasts,
        ILogger<ResourcesViewModel> logger)
        : base(toasts)
    {
        _store = store;
        _projects = projects;
        _opener = opener;
        _dialogs = dialogs;
        _localization = localization;
        _progress = progress;
        _logger = logger;
        _search = new TransientAction(TimeSpan.FromMilliseconds(SearchDelayMilliseconds), ApplyFilter);
        _localization.PropertyChanged += (_, _) => OnPropertyChanged(nameof(EmptyText));
    }

    protected override ILogger Logger => _logger;

    protected override LocalizationService Localization => _localization;

    public ObservableCollection<ResourceItemViewModel> Resources { get; } = [];

    [ObservableProperty]
    private string _searchText = "";

    public bool HasResources => Resources.Count > 0;

    public string EmptyText => _store.IsReadOnly
        ? _localization["Resources.ReadOnly"]
        : _localization[_all.Count == 0 ? "Resources.Empty" : "Resources.EmptyFiltered"];

    public int SelectedCount => _all.Count(x => x.IsSelected);

    private bool CanImportSelected() => SelectedCount > 0;

    public void Reload()
    {
        foreach (var item in _all)
        {
            item.PropertyChanged -= OnItemChanged;
        }

        _all =
        [
            .. _store.Current.Resources
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(x => new ResourceItemViewModel(
                    x,
                    _store.CoverPath(x),
                    ResourceOperations.IsExpired(x, File.Exists))),
        ];

        foreach (var item in _all)
        {
            item.PropertyChanged += OnItemChanged;
        }

        _selectedTags.IntersectWith(_store.Current.Tags);

        ApplyFilter();
    }

    public void Release()
    {
        foreach (var item in _all)
        {
            item.PropertyChanged -= OnItemChanged;
        }

        _all = [];
        Resources.Clear();
        _selectedTags.Clear();
        SearchText = "";

        OnPropertyChanged(nameof(HasResources));
        OnPropertyChanged(nameof(EmptyText));
        ImportSelectedCommand.NotifyCanExecuteChanged();
    }

    partial void OnSearchTextChanged(string value) => _search.Run();

    [RelayCommand]
    private void NewResource()
    {
        if (_store.IsReadOnly)
        {
            Status = _localization["Resources.ReadOnly"];
            return;
        }

        if (_dialogs.ShowResourceEditor(null)?.Result is { } result)
        {
            Save(result);
        }
    }

    [RelayCommand]
    private void EditResource(ResourceItemViewModel item)
    {
        if (_dialogs.ShowResourceEditor(item.Definition) is not { } outcome)
        {
            return;
        }

        if (outcome.Remove)
        {
            Remove(item.Definition);
        }
        else if (outcome.Result is { } result)
        {
            Save(result);
        }
    }

    [RelayCommand]
    private void Filter()
    {
        if (_dialogs.ShowTagFilter(_store.Current.Tags, _selectedTags) is not { } selected)
        {
            return;
        }

        _selectedTags.Clear();

        foreach (var tag in selected)
        {
            _selectedTags.Add(tag);
        }

        ApplyFilter();
    }

    [RelayCommand]
    private void ManageTags()
    {
        if (_store.IsReadOnly)
        {
            Status = _localization["Resources.ReadOnly"];
            return;
        }

        _dialogs.ShowTagManager();
        Reload();
    }

    [RelayCommand]
    private void OpenManual(ResourceItemViewModel item)
    {
        var manual = item.Definition.Manual.Trim();

        if (manual.Length == 0)
        {
            return;
        }

        try
        {
            if (ResourceManual.IsUrl(manual))
            {
                ShellLauncher.OpenUrl(ResourceManual.ToOpenableUrl(manual));
            }
            else if (!File.Exists(manual))
            {
                Status = _localization["Resources.Manual.Missing"];
            }
            else if (!ResourceManual.IsSupportedFile(manual))
            {
                Status = _localization["Resources.Manual.Unsupported"];
            }
            else
            {
                ShellLauncher.OpenFile(manual);
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "打开说明书失败：{Path}", manual);
            Status = _localization.Format("Resources.Manual.OpenFailed", manual);
        }
    }

    [RelayCommand]
    private Task ImportResource(ResourceItemViewModel item) =>
        ImportAsync([item.Definition]);

    [RelayCommand(CanExecute = nameof(CanImportSelected))]
    private Task ImportSelected() =>
        ImportAsync([.. _all.Where(x => x.IsSelected).Select(x => x.Definition)]);

    private void Remove(ResourceDefinition definition)
    {
        if (!_dialogs.ShowConfirm(
                _localization["Resources.Remove.Title"],
                _localization.Format("Resources.Remove.Message", definition.Name),
                _localization["Resources.Remove.Confirm"],
                danger: true))
        {
            return;
        }

        _store.Current.Resources.RemoveAll(x => x.Id == definition.Id);
        if (FinishSave(_store.Save()))
        {
            _store.DeleteCover(definition);
        }
    }

    private void Save(ResourceEditResult result)
    {
        var collection = _store.Current;
        var index = collection.Resources.FindIndex(x => x.Id == result.Definition.Id);

        if (index >= 0)
        {
            collection.Resources[index] = result.Definition;
        }
        else
        {
            collection.Resources.Add(result.Definition);
        }

        FinishSave(result.CoverPng is { } png
            ? _store.TrySaveWithCover(result.Definition, png)
            : _store.Save());
    }

    private bool FinishSave(bool saved)
    {
        if (!saved)
        {
            Status = _localization["Resources.SaveFailed"];
            _store.Reload();
        }

        Reload();
        return saved;
    }

    private async Task ImportAsync(IReadOnlyList<ResourceDefinition> definitions)
    {
        if (definitions.Count == 0)
        {
            return;
        }

        var choices = _projects.List()
            .Select(x => new ProjectChoice(
                x,
                PathUtil.NameOf(x),
                ProjectService.IsProject(x),
                _opener.Status(x) != UnityProjectStatus.Closed,
                AllowRunning: true))
            .OrderByDescending(x => x.IsRunning)
            .ToList();

        if (choices.Count == 0)
        {
            Status = _localization["Resources.Import.NoProject"];
            return;
        }

        if (_dialogs.ShowProjectPicker(choices, definitions.Count) is not { } path)
        {
            return;
        }

        if (!ProjectService.IsProject(path))
        {
            Status = _localization["Resources.Picker.Unreadable"];
            return;
        }

        UnityProject project;

        try
        {
            project = await _projects.OpenAsync(path, CancellationToken.None);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "打开项目失败：{Path}", path);
            Status = _localization.Format("Resources.Import.Failed", exception.Message);
            return;
        }

        // 检查和导入使用同一份清单，避免导入检查时缺失的包。
        var existing = definitions.SelectMany(x => x.UnityPackagePaths).ToList();
        var missing = existing.RemoveAll(file => !File.Exists(file));

        if (existing.Count == 0)
        {
            Status = _localization["Resources.Import.Nothing"];
            return;
        }

        try
        {
            DiskSpace.Ensure(project.ProjectDirectory, existing.Sum(x => new FileInfo(x).Length));
        }
        catch (InsufficientDiskSpaceException exception)
        {
            Status = _localization.FormatDiskSpace(exception);
            return;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Status = _localization.Format("Resources.Import.Failed", exception.Message);
            return;
        }

        ResourceImportConflicts conflicts;

        try
        {
            conflicts = await _progress.RunAsync(
                _localization["Resources.Import.Checking"],
                reporter => Task.Run(() => ResourceImporter.CheckConflictsAsync(
                    existing,
                    project.Io,
                    File.Exists,
                    reporter,
                    CancellationToken.None)));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "检查导入冲突失败：{Path}", path);
            Status = _localization.Format("Resources.Import.CheckFailed", exception.Message);
            return;
        }

        if (conflicts.HasConflicts && !ConfirmOverwrite(conflicts, PathUtil.NameOf(path)))
        {
            return;
        }

        ResourceImportOutcome outcome;

        try
        {
            outcome = await _progress.RunAsync(
                _localization["Resources.Import.Progress"],
                reporter => ResourceImporter.ImportAsync(existing, project.Io, File.Exists, reporter, CancellationToken.None));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "导入资源失败：{Path}", path);
            Status = _localization.Format("Resources.Import.Failed", exception.Message);
            return;
        }

        var failed = missing + outcome.Missing.Count + outcome.Failed.Count;
        Status = failed == 0
            ? _localization.Format("Resources.Import.Done", outcome.Imported)
            : _localization.Format("Resources.Import.Partial", outcome.Imported, failed);
    }

    private const int ConflictDetailLimit = 50;

    private bool ConfirmOverwrite(ResourceImportConflicts conflicts, string projectName)
    {
        var (existing, batch) = conflicts;
        var hasBatch = batch.Count > 0;
        var lines = new List<string>();

        // 两类冲突共用展示上限，避免其中一类挤掉另一类。
        var batchLimit = Math.Max(ConflictDetailLimit / 2, ConflictDetailLimit - existing.Count);
        var existingLimit = ConflictDetailLimit - Math.Min(batch.Count, batchLimit);

        if (hasBatch)
        {
            lines.Add(_localization.Format("Resources.Import.Conflict.BatchHeading", batch.Count));
            lines.AddRange(batch.Take(batchLimit).Select(DescribeBatchConflict));

            if (existing.Count > 0)
            {
                lines.Add("");
                lines.Add(_localization.Format("Resources.Import.Conflict.ExistingHeading", existing.Count));
            }
        }

        lines.AddRange(existing.Take(existingLimit).Select(x => x is { PathExists: false, MetaExists: true }
            ? _localization.Format("Resources.Import.Conflict.MetaOnlyItem", x.Path)
            : x.Path));

        var hidden = existing.Count + batch.Count - ConflictDetailLimit;
        if (hidden > 0)
        {
            lines.Add(_localization.Format("Resources.Import.Conflict.More", hidden));
        }

        return _dialogs.ShowChoice(
            _localization[hasBatch ? "Resources.Import.Conflict.BatchTitle" : "Resources.Import.Conflict.Title"],
            hasBatch
                ? _localization.Format("Resources.Import.Conflict.BatchMessage", projectName)
                : _localization.Format("Resources.Import.Conflict.Message", projectName, existing.Count),
            _localization[hasBatch ? "Resources.Import.Conflict.BatchConfirm" : "Resources.Import.Conflict.Confirm"],
            extraText: _localization["Dialog.Cancel"],
            confirmDanger: true,
            detailTitle: _localization["Resources.Import.Conflict.DetailTitle"],
            detailBody: string.Join(Environment.NewLine, lines),
            width: 560) == ConfirmChoice.Confirm;
    }

    private string DescribeBatchConflict(ResourceBatchConflict conflict)
    {
        var paths = conflict.PackagePaths;
        var comparer = StringComparer.OrdinalIgnoreCase;
        var names = paths.Select(path => Path.GetFileName(path)).ToArray();
        var ambiguous = names.Distinct(comparer).Count() < paths.Distinct(comparer).Count();
        var order = string.Join(" → ", ambiguous ? paths : names);
        return _localization.Format("Resources.Import.Conflict.BatchItem", conflict.Path, order);
    }

    private void ApplyFilter()
    {
        var query = SearchText.Trim();
        var matches = new List<(int Rank, ResourceItemViewModel Item)>();

        foreach (var item in _all)
        {
            if (_selectedTags.Count > 0
                && !item.Tags.Any(x => _selectedTags.Contains(x)))
            {
                continue;
            }

            var rank = 0;

            if (query.Length > 0)
            {
                if (ApproximateMatch.Rank(query, item.Name) is not { } value)
                {
                    continue;
                }

                rank = value;
            }

            matches.Add((rank, item));
        }

        Resources.Clear();

        foreach (var item in matches
            .OrderBy(x => x.Rank)
            .ThenBy(x => x.Item.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(x => x.Item))
        {
            Resources.Add(item);
        }

        OnPropertyChanged(nameof(HasResources));
        OnPropertyChanged(nameof(EmptyText));
        ImportSelectedCommand.NotifyCanExecuteChanged();
    }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ResourceItemViewModel.IsSelected))
        {
            return;
        }

        ImportSelectedCommand.NotifyCanExecuteChanged();
    }
}
