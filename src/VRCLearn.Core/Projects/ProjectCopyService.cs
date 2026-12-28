using VRCLearn.Core.Configuration;
using VRCLearn.Core.IO;

namespace VRCLearn.Core.Projects;

public sealed class ProjectCopyService(IFileIoFactory fileIo)
{
    private const int SiblingAttempts = 100;

    public async Task CopyAsync(
        UnityProject project,
        string destinationDirectory,
        IProgress<FileProgress>? progress,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var target = PathUtil.Normalize(destinationDirectory);
        var source = project.ProjectDirectory;
        if (!Path.IsPathFullyQualified(destinationDirectory)
            || !PathUtil.IsSafePathSegment(Path.GetFileName(target))
            || PathUtil.SamePath(target, source)
            || PathUtil.IsUnder(target, source)
            || PathUtil.IsUnder(source, target)
            || PathUtil.ParentOf(target) is not { } parent)
        {
            throw new InvalidCopyTargetException(target);
        }

        CheckPath(source);
        CheckPath(target);
        var existing = Directory.Exists(target);
        if (File.Exists(target) || (existing && Directory.EnumerateFileSystemEntries(target).Any()))
        {
            throw new InvalidCopyTargetException(target);
        }

        var content = await Task.Run(() =>
        {
            var files = ProjectFiles.Collect(project, new ProjectFileFilter(ExcludeLibrary: false));
            var bytes = files.Files.Sum(file =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return new FileInfo(Path.Combine(source, file)).Length;
            });
            DiskSpace.Ensure(parent, bytes);
            return files;
        }, cancellationToken).ConfigureAwait(false);

        var staging = Path.Combine(parent, $".vcl-copy-{Guid.NewGuid():N}");
        Directory.CreateDirectory(staging);
        try
        {
            var destination = fileIo.For(staging);
            await CopyFilesAsync(project, content, destination, progress, cancellationToken).ConfigureAwait(false);
            if (!destination.FileExists(UnityProject.ProjectVersionPath))
            {
                throw new InvalidDataException(UnityProject.ProjectVersionPath);
            }

            cancellationToken.ThrowIfCancellationRequested();
            CheckPath(target);
            // 不合并目标目录。若复制期间有人写入，非递归删除或移动会失败。
            if (existing)
            {
                Directory.Delete(target, recursive: false);
            }

            try
            {
                Directory.Move(staging, target);
            }
            catch
            {
                if (existing && !Directory.Exists(target) && !File.Exists(target))
                {
                    Directory.CreateDirectory(target);
                }

                throw;
            }
        }
        catch (Exception failure)
        {
            try
            {
                Directory.Delete(staging, recursive: true);
            }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            {
                throw new IOException(staging, new AggregateException(failure, cleanup));
            }

            throw;
        }
    }

    private static void CheckPath(string path)
    {
        for (var directory = new DirectoryInfo(path); directory is not null; directory = directory.Parent)
        {
            if (directory.Exists && directory.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                throw new InvalidCopyTargetException(directory.FullName);
            }
        }
    }

    private static async Task CopyFilesAsync(
        UnityProject project,
        ProjectContent content,
        IFileIo destination,
        IProgress<FileProgress>? progress,
        CancellationToken cancellationToken)
    {
        var total = content.Directories.Count + content.Files.Count;
        var done = 0;

        foreach (var directory in content.Directories)
        {
            cancellationToken.ThrowIfCancellationRequested();

            destination.CreateDirectory(directory);
            progress?.Report(new FileProgress(total, ++done));
        }

        foreach (var file in content.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await using var source = await project.Io
                .OpenReadOrNullAsync(file, cancellationToken)
                .ConfigureAwait(false);

            if (source is null)
            {
                throw new FileNotFoundException(file, file);
            }

            await using (var target = await destination.CreateAsync(file, cancellationToken).ConfigureAwait(false))
            {
                await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
                if (source.CanSeek && target.CanSeek && source.Length != target.Length)
                {
                    throw new IOException(file);
                }
            }

            progress?.Report(new FileProgress(total, ++done));
        }
    }

    public static string FreeSiblingPath(IFileIo parent, string name)
    {
        for (var i = 0; i < SiblingAttempts; i++)
        {
            var candidate = i == 0 ? $"{name}-Migrated" : $"{name}-Migrated-{i}";

            if (!parent.DirectoryExists(candidate) && !parent.FileExists(candidate))
            {
                return candidate;
            }
        }

        throw new IOException($"试了 {SiblingAttempts} 个名字都已经被占了：{name}-Migrated");
    }
}

public sealed class InvalidCopyTargetException(string path) : IOException(path);
