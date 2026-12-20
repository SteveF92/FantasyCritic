using System.Text.Json;
using FantasyCritic.AWS;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Utilities;
using FantasyCritic.RdsSnapshotManager.Configuration;
using NodaTime.Text;
using Serilog;

namespace FantasyCritic.RdsSnapshotManager.Services;

//Finds and downloads the dumps in the S3 bucket, whichever of this tool and the worker's ArchiveDatabase job put them there.
public sealed class ArchivedDumpService
{
    private static readonly ILogger _logger = Log.ForContext<ArchivedDumpService>();

    public const int GlacierRestoreDays = 7;

    private readonly S3DatabaseArchiveLocation _bucket;
    private readonly RdsSnapshotManagerOptions _options;

    //The location must have no prefix: the worker's dumps are outside the one this tool uploads under.
    public ArchivedDumpService(S3DatabaseArchiveLocation bucket, RdsSnapshotManagerOptions options)
    {
        _bucket = bucket;
        _options = options;
    }

    public async Task<IReadOnlyList<ArchivedDumpFolder>> GetFolders(CancellationToken cancellationToken)
    {
        var objects = await _bucket.List(string.Empty, cancellationToken);
        return ArchivedDumpFolders.Build(objects);
    }

    //An RDS snapshot's name needn't hold its date, so that comes from its manifest.
    public async Task<IReadOnlyList<ArchivedDump>> GetDumpsWithTimes(ArchivedDumpFolder folder, CancellationToken cancellationToken)
    {
        if (!ArchivedDumpFolders.HoldsRdsSnapshots(folder.Path))
        {
            return folder.Dumps;
        }

        var objects = await _bucket.List(folder.Path, cancellationToken);
        var objectsByKey = objects.ToDictionary(x => x.Key);
        return await Task.WhenAll(folder.Dumps.Select(x => AddSnapshotTime(x, folder.Path, objectsByKey, cancellationToken)));
    }

    //A manifest the lifecycle rule has moved to Glacier can't be read, so that snapshot's date is unknown.
    private async Task<ArchivedDump> AddSnapshotTime(ArchivedDump dump, string folderPath,
        IReadOnlyDictionary<string, ArchivedObject> objectsByKey, CancellationToken cancellationToken)
    {
        var pathAboveSnapshots = folderPath[..^SnapshotArchiveNames.FolderPrefix.Length];
        var manifestKey = pathAboveSnapshots + SnapshotArchiveNames.BuildManifestKey(dump.Name);
        if (!objectsByKey.TryGetValue(manifestKey, out var manifestObject) || manifestObject.Availability != ArchivedObjectAvailability.Available)
        {
            return dump;
        }

        var manifest = JsonSerializer.Deserialize<SnapshotArchiveManifest>(await _bucket.ReadText(manifestKey, cancellationToken))
            ?? throw new InvalidOperationException($"{manifestKey} is empty.");
        var snapshotCreateTime = InstantPattern.General.Parse(manifest.SnapshotCreateTime).Value;
        return dump with { EasternTime = snapshotCreateTime.InZone(TimeExtensions.EasternTimeZone).LocalDateTime };
    }

    //Apart from the staging directory's own dumps, since the download is deleted after the import and may share a name with one.
    public async Task<string> Download(ArchivedDump dump, CancellationToken cancellationToken)
    {
        var localPath = Path.Combine(_options.LocalStagingDirectory, "s3-downloads", Path.GetFileName(dump.Object.Key));
        Directory.CreateDirectory(Path.GetDirectoryName(localPath)!);
        _logger.Information("Downloading {Key} to {Path}", dump.Object.Key, localPath);
        await _bucket.Download(dump.Object.Key, localPath, cancellationToken);
        return localPath;
    }

    public Task RequestGlacierRestore(ArchivedDump dump, CancellationToken cancellationToken) =>
        _bucket.RequestGlacierRestore(dump.Object.Key, GlacierRestoreDays, cancellationToken);
}
