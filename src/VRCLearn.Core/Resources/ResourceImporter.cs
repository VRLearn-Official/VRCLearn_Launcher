using VRCLearn.Core.IO;
using VRCLearn.Core.Projects;
using VRCLearn.Core.Templates;

namespace VRCLearn.Core.Resources;

public sealed record ResourceImportOutcome(
    int Imported,
    IReadOnlyList<string> Failed,
    IReadOnlyList<string> Missing);

public sealed record ResourceImportConflict(
    string Path,
    bool PathExists,
    bool MetaExists);

public sealed record ResourceBatchConflict(string Path, IReadOnlyList<string> PackagePaths);

public sealed record ResourceImportConflicts(
    IReadOnlyList<ResourceImportConflict> Existing,
    IReadOnlyList<ResourceBatchConflict> WithinBatch)
{
    public bool HasConflicts => Existing.Count > 0 || WithinBatch.Count > 0;
}

public static class ResourceImporter
{
    public static async Task<IReadOnlyList<ResourceImportConflict>> FindExistingAsync(
        IReadOnlyList<string> packagePaths,
        IFileIo destination,
        Func<string, bool> fileExists,
        IProgress<FileProgress>? progress,
        CancellationToken cancellationToken) =>
        (await CheckConflictsAsync(packagePaths, destination, fileExists, progress, cancellationToken)
            .ConfigureAwait(false)).Existing;

    public static async Task<ResourceImportConflicts> CheckConflictsAsync(
        IReadOnlyList<string> packagePaths,
        IFileIo destination,
        Func<string, bool> fileExists,
        IProgress<FileProgress>? progress,
        CancellationToken cancellationToken)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var conflicts = new Dictionary<string, ResourceImportConflict>(comparer);
        var lastWriter = new Dictionary<string, string>(comparer);
        var overlaps = new Dictionary<string, List<string>>(comparer);
        var done = 0;

        foreach (var path in packagePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!fileExists(path))
            {
                throw new FileNotFoundException(Path.GetFileName(path), path);
            }

            try
            {
                await using var stream = File.OpenRead(path);

                var targets = await UnityPackageImporter
                    .ReadTargetsAsync(stream, cancellationToken)
                    .ConfigureAwait(false);

                if (targets.Count == 0)
                {
                    throw new InvalidDataException();
                }

                var packagePath = Path.GetFullPath(path);
                foreach (var target in targets)
                {
                    var pathExists = !target.IsDirectory && CheckFile(target.Path, packagePath);
                    var metaExists = target.HasMetadata && CheckFile($"{target.Path}.meta", packagePath);

                    if (!pathExists && !metaExists)
                    {
                        continue;
                    }

                    conflicts.TryGetValue(target.Path, out var prior);
                    conflicts[target.Path] = new ResourceImportConflict(
                        prior?.Path ?? target.Path,
                        pathExists || prior?.PathExists == true,
                        metaExists || prior?.MetaExists == true);
                }
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                throw new InvalidDataException(Path.GetFileName(path), exception);
            }

            done++;
            progress?.Report(new FileProgress(packagePaths.Count, done));
        }

        return new ResourceImportConflicts(
            [.. conflicts.Values.OrderBy(x => x.Path, comparer)],
            [.. overlaps.OrderBy(x => x.Key, comparer).Select(x => new ResourceBatchConflict(x.Key, x.Value))]);

        // 只记录实际写入的文件。第二个包写入同一路径时才需要保存导入顺序。
        bool CheckFile(string file, string package)
        {
            var exists = destination.FileExists(file);
            if (packagePaths.Count == 1 || lastWriter.TryAdd(file, package))
            {
                return exists;
            }

            var previous = lastWriter[file];
            if (comparer.Equals(previous, package))
            {
                return exists;
            }

            if (!overlaps.TryGetValue(file, out var writers))
            {
                writers = [previous];
                overlaps.Add(file, writers);
            }

            writers.Add(package);
            lastWriter[file] = package;

            return exists;
        }
    }

    public static async Task<ResourceImportOutcome> ImportAsync(
        IReadOnlyList<string> packagePaths,
        IFileIo destination,
        Func<string, bool> fileExists,
        IProgress<FileProgress>? progress,
        CancellationToken cancellationToken)
    {
        var imported = 0;
        var failed = new List<string>();
        var missing = new List<string>();
        var done = 0;

        foreach (var path in packagePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!fileExists(path))
            {
                missing.Add(path);
            }
            else
            {
                try
                {
                    await using var stream = File.OpenRead(path);

                    await UnityPackageImporter.ImportAsync(destination, stream, cancellationToken)
                        .ConfigureAwait(false);

                    imported++;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception exception) when (exception is not OutOfMemoryException)
                {
                    failed.Add(path);
                }
            }

            done++;
            progress?.Report(new FileProgress(packagePaths.Count, done));
        }

        return new ResourceImportOutcome(imported, failed, missing);
    }
}
