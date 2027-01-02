using VRCLearn.Core.Configuration;
using VRCLearn.Core.IO;
using VRCLearn.Core.Vpm;

namespace VRCLearn.Core.Projects;

public enum AddProjectStatus
{
    Added,
    AlreadyAdded,

    NotAProject,
    SaveFailed,
}

public enum RemoveProjectStatus
{
    Success,
    NotFound,

    /// <summary>磁盘上的目录没能删掉。</summary>
    Failed,
    SaveFailed,
}

public enum RenameProjectStatus
{
    Success,
    NotFound,

    /// <summary>空名字，或者含文件系统不接受的字符。</summary>
    InvalidName,

    /// <summary>目标名字已经被别的目录占了。</summary>
    AlreadyExists,

    /// <summary>名字没问题，但磁盘上没能改（被占用、没权限、太长）。</summary>
    Failed,
    SaveFailed,
}

/// <summary>列表只是启动器自己的记录，移除默认不碰磁盘上的项目。</summary>
public sealed class ProjectService
{
    private readonly ILauncherSettingsStore _settingsStore;
    private readonly IFileIoFactory _fileIo;

    public ProjectService(ILauncherSettingsStore settingsStore, IFileIoFactory fileIo)
    {
        _settingsStore = settingsStore;
        _fileIo = fileIo;
    }

    private LauncherSettings Settings => _settingsStore.Current;

    /// <summary>顺序就是添加顺序。</summary>
    public IReadOnlyList<string> List() => [.. Settings.UserProjects];

    public IReadOnlyList<string> Categories => [.. Settings.ProjectCategories];

    public IReadOnlyList<string> CategoriesOf(string path) =>
        Settings.ProjectCategoryAssignments.TryGetValue(path, out var names) ? [.. names] : [];

    public CategoryDraft CreateCategoryDraft(string projectPath) => new(Settings, projectPath);

    public bool SaveCategories(CategoryDraft draft)
    {
        var settings = Settings;
        var categories = settings.ProjectCategories;
        var assignments = settings.ProjectCategoryAssignments;

        settings.ProjectCategoryAssignments = draft.BuildAssignments(settings);
        settings.ProjectCategories = [.. draft.Categories];
        if (!_settingsStore.Save())
        {
            settings.ProjectCategories = categories;
            settings.ProjectCategoryAssignments = assignments;
            return false;
        }

        return true;
    }

    public static bool IsProject(string projectPath) =>
        HasProjectVersion(PathUtil.Normalize(projectPath));

    private static bool HasProjectVersion(string fullPath) =>
        File.Exists(Path.Combine(fullPath, ProjectVersionFile));

    public AddProjectStatus Add(string projectPath)
    {
        var fullPath = PathUtil.Normalize(projectPath);

        if (Settings.UserProjects.Contains(fullPath, StringComparer.OrdinalIgnoreCase))
        {
            return AddProjectStatus.AlreadyAdded;
        }

        if (!HasProjectVersion(fullPath))
        {
            return AddProjectStatus.NotAProject;
        }

        Settings.UserProjects.Add(fullPath);
        if (!_settingsStore.Save())
        {
            Settings.UserProjects.Remove(fullPath);
            return AddProjectStatus.SaveFailed;
        }

        return AddProjectStatus.Added;
    }

    public RemoveProjectStatus Remove(string projectPath)
    {
        var fullPath = PathUtil.Normalize(projectPath);
        var index = Settings.UserProjects.FindIndex(x => string.Equals(x, fullPath, StringComparison.OrdinalIgnoreCase));

        if (index < 0)
        {
            return RemoveProjectStatus.NotFound;
        }

        var original = Settings.UserProjects[index];
        Settings.UserProjects.RemoveAt(index);
        Settings.ProjectCategoryAssignments.Remove(original, out var categories);
        if (!_settingsStore.Save())
        {
            Settings.UserProjects.Insert(index, original);
            if (categories is not null)
            {
                Settings.ProjectCategoryAssignments[original] = categories;
            }

            return RemoveProjectStatus.SaveFailed;
        }

        return RemoveProjectStatus.Success;
    }

    /// <summary>删掉项目目录，再把它从列表里去掉。目录没删掉时列表保持不动。</summary>
    public RemoveProjectStatus RemoveFromDisk(string projectPath, IProgress<FileProgress>? progress = null)
    {
        var fullPath = PathUtil.Normalize(projectPath);

        if (!Settings.UserProjects.Contains(fullPath, StringComparer.OrdinalIgnoreCase))
        {
            return RemoveProjectStatus.NotFound;
        }

        if (Path.GetDirectoryName(fullPath) is not { } parent)
        {
            return RemoveProjectStatus.Failed;
        }

        try
        {
            if (!HasProjectVersion(fullPath))
            {
                return RemoveProjectStatus.Failed;
            }

            // 工程目录本身或其上级目录可能已经被替换成指向其他位置的链接。
            for (var directory = new DirectoryInfo(fullPath); directory is not null; directory = directory.Parent)
            {
                if (directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    return RemoveProjectStatus.Failed;
                }
            }

            _fileIo.For(parent).DeleteDirectoryTree(Path.GetFileName(fullPath), progress);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return RemoveProjectStatus.Failed;
        }

        Settings.UserProjects.RemoveAll(path => string.Equals(path, fullPath, StringComparison.OrdinalIgnoreCase));
        Settings.ProjectCategoryAssignments.Remove(fullPath);
        return _settingsStore.Save() ? RemoveProjectStatus.Success : RemoveProjectStatus.SaveFailed;
    }

    /// <summary>改项目目录的名字，列表里记的路径跟着改。</summary>
    public RenameProjectStatus Rename(string projectPath, string newName)
    {
        var fullPath = PathUtil.Normalize(projectPath);
        var index = Settings.UserProjects.FindIndex(x => string.Equals(x, fullPath, StringComparison.OrdinalIgnoreCase));

        if (index < 0)
        {
            return RenameProjectStatus.NotFound;
        }

        if (!IsValidName(newName) || Path.GetDirectoryName(fullPath) is not { Length: > 0 } parentPath)
        {
            return RenameProjectStatus.InvalidName;
        }

        var parent = _fileIo.For(parentPath);
        var newPath = Path.Combine(parentPath, newName);

        // 路径对应的目录即使已被移走，也不能覆盖列表里另一个项目的分类。
        if (parent.DirectoryExists(newName)
            || Settings.UserProjects.Contains(newPath, StringComparer.OrdinalIgnoreCase))
        {
            return RenameProjectStatus.AlreadyExists;
        }

        try
        {
            parent.MoveDirectory(Path.GetFileName(fullPath), newName);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return RenameProjectStatus.Failed;
        }

        if (Settings.ProjectCategoryAssignments.Remove(Settings.UserProjects[index], out var categories))
        {
            Settings.ProjectCategoryAssignments[newPath] = categories;
        }

        Settings.UserProjects[index] = newPath;
        return _settingsStore.Save() ? RenameProjectStatus.Success : RenameProjectStatus.SaveFailed;
    }

    public static bool IsValidName(string name) => PathUtil.IsSafePathSegment(name);

    public Task<UnityProject> OpenAsync(string projectPath, CancellationToken cancellationToken) =>
        UnityProject.LoadAsync(_fileIo.For(PathUtil.Normalize(projectPath)), cancellationToken);

    private static string ProjectVersionFile =>
        UnityProject.ProjectVersionPath.Replace('/', Path.DirectorySeparatorChar);
}
