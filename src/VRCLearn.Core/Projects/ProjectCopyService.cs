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

        var destination = fileIo.For(PathUtil.Normalize(destinationDirectory));
        var sourceDirectory = project.ProjectDirectory;
        if (!Path.IsPathFullyQualified(destinationDirectory)
            || PathUtil.SamePath(destination.RootDirectory, sourceDirectory)
            || PathUtil.IsUnder(destination.RootDirectory, sourceDirectory)
            || PathUtil.IsUnder(sourceDirectory, destination.RootDirectory)
            || destination.FileExists("")
            || destination.ListEntries("").Count != 0)
        {
            throw new InvalidCopyTargetException(destinationDirectory);
        }

        var content = ProjectFiles.Collect(
            project,
            new ProjectFileFilter(ExcludeLibrary: false));

        var total = content.Directories.Count + content.Files.Count;
        var done = 0;

        destination.CreateDirectory("");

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
                progress?.Report(new FileProgress(total, ++done));

                continue;
            }

            await using (var target = await destination.CreateNewAsync(file, cancellationToken).ConfigureAwait(false))
            {
                await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
            }

            progress?.Report(new FileProgress(total, ++done));
        }
    }

    public static string FreeSiblingPath(IFileIo parent, string name)
    {
        for (var i = 0; i < SiblingAttempts; i++)
        {
            var candidate = i == 0 ? $"{name}-Migrated" : $"{name}-Migrated-{i}";

            if (!parent.DirectoryExists(candidate))
            {
                return candidate;
            }
        }

        throw new IOException($"试了 {SiblingAttempts} 个名字都已经被占了：{name}-Migrated");
    }
}

public sealed class InvalidCopyTargetException(string path) : IOException(path);
