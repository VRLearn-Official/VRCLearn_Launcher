using Microsoft.Extensions.Logging;
using VRCLearn.Core.Configuration;
using VRCLearn.Core.Resources;
using VRCLearn.Infrastructure.IO;

namespace VRCLearn.Infrastructure.Storage;

public sealed class ResourceStore(
    AppPaths paths,
    GuiConfigStore configs,
    ILogger<ResourceStore> logger) : IResourceStore
{
    private readonly Lock _gate = new();
    private ResourceCollection? _current;
    private bool _readOnly;

    public bool IsReadOnly
    {
        get
        {
            lock (_gate)
            {
                _ = Current;
                return _readOnly;
            }
        }
    }

    public ResourceCollection Current
    {
        get
        {
            lock (_gate)
            {
                return _current ??= JsonFileStore.Load<ResourceCollection>(
                    paths.ResourcesFile,
                    OnLoadFailure,
                    OnLoadFailure);
            }
        }
    }

    private void OnLoadFailure(string message)
    {
        _readOnly = true;
        logger.LogWarning("{Message}", message);
    }

    public void Reload()
    {
        lock (_gate)
        {
            _current = null;
            _readOnly = false;
        }
    }

    public bool Save()
    {
        lock (_gate)
        {
            var current = Current;
            return !_readOnly && JsonFileStore.Save(
                paths.ResourcesFile,
                current,
                message => logger.LogWarning("{Message}", message));
        }
    }

    public string CoverPath(ResourceDefinition resource) =>
        string.IsNullOrWhiteSpace(resource.CoverPath) ? "" : ResolveCoverPath(resource.CoverPath);

    private string ResolveCoverPath(string coverPath)
    {
        try
        {
            var path = Path.IsPathFullyQualified(coverPath)
                ? Path.GetFullPath(coverPath)
                : Path.GetFullPath(Path.Combine(
                    paths.ResourcesDirectory,
                    coverPath.Replace('/', Path.DirectorySeparatorChar)));

            return IsAllowed(path) ? path : "";
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            logger.LogWarning(exception, "封面路径不合法：{Path}", coverPath);
            return "";
        }
    }

    private bool IsAllowed(string path)
    {
        if (IsUnder(path, paths.ResourcesDirectory))
        {
            return true;
        }

        var managed = configs.Current.ManagedDataDirectory;

        return managed.Length > 0
            && Path.IsPathFullyQualified(managed)
            && IsUnder(path, managed);
    }

    private static bool IsUnder(string path, string root)
    {
        var fullRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));

        return path.StartsWith(fullRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    public bool TrySaveWithCover(ResourceDefinition resource, ReadOnlyMemory<byte> png)
    {
        lock (_gate)
        {
            if (IsReadOnly)
            {
                return false;
            }

            // 新封面使用独立文件。索引保存成功前，旧记录仍能找到原图。
            var oldCover = resource.CoverPath;
            var relative = $"covers/{Guid.NewGuid():N}.png";
            var path = ResolveCoverPath(relative);
            var created = false;
            var saved = false;
            try
            {
                Directory.CreateDirectory(paths.ResourceCoversDirectory);
                using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                {
                    created = true;
                    stream.Write(png.Span);
                }

                resource.CoverPath = relative;
                saved = Save();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "保存资源封面失败：{Path}", path);
            }
            finally
            {
                if (!saved && created)
                {
                    resource.CoverPath = oldCover;
                    FileCleanup.TryDelete(path);
                }
            }

            if (saved && !string.IsNullOrWhiteSpace(oldCover))
            {
                DeleteUnusedCover(ResolveCoverPath(oldCover));
            }

            return saved;
        }
    }

    public void DeleteCover(ResourceDefinition resource) => DeleteUnusedCover(CoverPath(resource));

    private void DeleteUnusedCover(string path)
    {
        if (path.Length == 0 || !IsUnder(path, paths.ResourceCoversDirectory)
            || Current.Resources.Any(x => string.Equals(CoverPath(x), path, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "删除资源封面失败：{Path}", path);
        }
    }
}
