using FantasyCritic.AWS;
using FantasyCritic.Lib.Interfaces;
using FantasyCritic.RdsSnapshotManager.Configuration;
using FantasyCritic.RdsSnapshotManager.Services;
using Serilog;

namespace FantasyCritic.RdsSnapshotManager.Console;

public sealed class MainMenu
{
    private readonly SnapshotCreateService _snapshotCreateService;
    private readonly IRDSManager _defaultSourceRdsManager;
    private readonly RestoreSnapshotService _restoreSnapshotService;
    private readonly DumpAndPublishService _dumpAndPublishService;
    private readonly LocalImportService _localImportService;
    private readonly LocalDatabaseCleanService _localDatabaseCleanService;
    private readonly ManualUploadService _manualUploadService;
    private readonly SnapshotArchiveService? _snapshotArchiveService;
    private readonly ArchivedDumpService? _archivedDumpService;
    private readonly RdsSnapshotManagerOptions _options;

    public MainMenu(
        SnapshotCreateService snapshotCreateService,
        IRDSManager defaultSourceRdsManager,
        RestoreSnapshotService restoreSnapshotService,
        DumpAndPublishService dumpAndPublishService,
        LocalImportService localImportService,
        LocalDatabaseCleanService localDatabaseCleanService,
        ManualUploadService manualUploadService,
        SnapshotArchiveService? snapshotArchiveService,
        ArchivedDumpService? archivedDumpService,
        RdsSnapshotManagerOptions options)
    {
        _snapshotCreateService = snapshotCreateService;
        _defaultSourceRdsManager = defaultSourceRdsManager;
        _restoreSnapshotService = restoreSnapshotService;
        _dumpAndPublishService = dumpAndPublishService;
        _localImportService = localImportService;
        _localDatabaseCleanService = localDatabaseCleanService;
        _manualUploadService = manualUploadService;
        _snapshotArchiveService = snapshotArchiveService;
        _archivedDumpService = archivedDumpService;
        _options = options;
    }

    public async Task Run(CancellationToken cancellationToken)
    {
        while (true)
        {
            System.Console.WriteLine();
            System.Console.WriteLine("RDS Snapshot Manager");
            System.Console.WriteLine("1. Create snapshot");
            System.Console.WriteLine("2. Restore snapshot to instance (sanitized)");
            System.Console.WriteLine("3. Dump & publish raw backup (unsanitized)");
            System.Console.WriteLine("4. Import local dump to Docker (sanitized)");
            System.Console.WriteLine("5. Clean local Docker database (scrub sensitive data)");
            System.Console.WriteLine("6. Upload existing local dump to a destination (retry a failed upload)");
            System.Console.WriteLine("7. Archive manual snapshots to S3 (restores each to a temporary instance)");
            System.Console.WriteLine("8. Import archived dump from S3 to Docker (sanitized)");
            System.Console.WriteLine("0. Exit");
            System.Console.Write("Select option: ");

            var choice = System.Console.ReadLine();
            switch (choice)
            {
                case "1":
                    await CreateSnapshot(cancellationToken);
                    break;
                case "2":
                    await RestoreSnapshotToInstance(cancellationToken);
                    break;
                case "3":
                    await DumpAndPublish(cancellationToken);
                    break;
                case "4":
                    await ImportLocalDump(cancellationToken);
                    break;
                case "5":
                    await CleanLocalDatabase(cancellationToken);
                    break;
                case "6":
                    await UploadExistingDump(cancellationToken);
                    break;
                case "7":
                    await ArchiveSnapshots(cancellationToken);
                    break;
                case "8":
                    await ImportArchivedDump(cancellationToken);
                    break;
                case "0":
                    return;
                default:
                    System.Console.WriteLine("Invalid option.");
                    break;
            }
        }
    }

    private async Task CreateSnapshot(CancellationToken cancellationToken)
    {
        var instance = RdsInstanceLookup.GetDefaultSnapshotSource(_options.RdsInstances);
        var instanceName = instance.InstanceName;

        System.Console.Write("Custom snapshot name (leave blank for auto-generated): ");
        var customName = System.Console.ReadLine();
        if (string.IsNullOrWhiteSpace(customName))
        {
            customName = null;
        }

        try
        {
            var result = await _snapshotCreateService.CreateSnapshot(instanceName, customName, cancellationToken);
            if (result.IsSuccess)
            {
                System.Console.WriteLine($"Snapshot created: {result.Value}");
            }
            else
            {
                System.Console.WriteLine($"Failed to create snapshot: {result.Error}");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to create snapshot.");
            System.Console.WriteLine($"Failed to create snapshot: {ex.Message}");
        }
    }

    private async Task RestoreSnapshotToInstance(CancellationToken cancellationToken)
    {
        try
        {
            var snapshots = await _defaultSourceRdsManager.GetRecentSnapshots();
            var recentSnapshots = snapshots
                .OrderByDescending(x => x.CreationTime)
                .Take(10)
                .ToList();

            var snapshotIdentifier = SnapshotPicker.PickSnapshot(recentSnapshots);
            if (snapshotIdentifier is null)
            {
                return;
            }

            var destinationKey = InstancePicker.PickInstanceKey(_options.RdsInstances, i => i.EnableWriteOperations);
            if (destinationKey is null)
            {
                return;
            }

            var destinationInstanceName = _options.RdsInstances[destinationKey].InstanceName;
            System.Console.Write(
                $"Restore snapshot '{snapshotIdentifier}' onto '{destinationKey}' ({destinationInstanceName})? " +
                "This will overwrite the instance and scrub PII. (y/N): ");
            var confirmation = System.Console.ReadLine();
            if (!string.Equals(confirmation, "y", StringComparison.OrdinalIgnoreCase))
            {
                System.Console.WriteLine("Cancelled.");
                return;
            }

            Log.Information("Starting restore of {Snapshot} to {Destination}", snapshotIdentifier, destinationKey);
            var result = await _restoreSnapshotService.Restore(snapshotIdentifier, destinationKey, cancellationToken);
            if (result.IsSuccess)
            {
                System.Console.WriteLine("Restore complete.");
            }
            else
            {
                System.Console.WriteLine($"Restore failed: {result.Error}");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Restore failed.");
            System.Console.WriteLine($"Restore failed: {ex.Message}");
        }
    }

    private async Task DumpAndPublish(CancellationToken cancellationToken)
    {
        var instanceKey = InstancePicker.PickInstanceKey(_options.RdsInstances);
        if (instanceKey is null)
        {
            System.Console.WriteLine("Invalid instance selection.");
            return;
        }

        try
        {
            Log.Information("Starting dump and publish from {Instance}", instanceKey);
            var result = await _dumpAndPublishService.DumpAndPublish(instanceKey, cancellationToken);
            if (result.IsSuccess)
            {
                System.Console.WriteLine($"Dump complete: {result.Value}");
            }
            else
            {
                System.Console.WriteLine($"Dump and publish failed: {result.Error}");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Dump and publish failed.");
            System.Console.WriteLine($"Dump and publish failed: {ex.Message}");
        }
    }

    private async Task ImportLocalDump(CancellationToken cancellationToken)
    {
        var dumpPath = DumpFilePicker.PickDumpFile(_options);
        if (dumpPath is null)
        {
            return;
        }

        await ImportDump(dumpPath, cancellationToken);
    }

    private async Task ImportDump(string dumpPath, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _localImportService.Import(dumpPath, dropExistingDatabase: false, cancellationToken);
            if (result.IsFailure && result.Error.Contains("not empty", StringComparison.OrdinalIgnoreCase))
            {
                System.Console.Write("Database is not empty. Drop it and import? (y/N): ");
                var dropResponse = System.Console.ReadLine();
                if (string.Equals(dropResponse, "y", StringComparison.OrdinalIgnoreCase))
                {
                    result = await _localImportService.Import(dumpPath, dropExistingDatabase: true, cancellationToken);
                }
            }

            if (result.IsSuccess)
            {
                System.Console.WriteLine("Import complete.");
            }
            else
            {
                System.Console.WriteLine($"Import failed: {result.Error}");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Import failed.");
            System.Console.WriteLine($"Import failed: {ex.Message}");
        }
    }

    private async Task CleanLocalDatabase(CancellationToken cancellationToken)
    {
        System.Console.WriteLine();
        System.Console.WriteLine("This scrubs emails, passwords, external logins, Discord data, unprocessed bids/drops in non-test leagues, and Patreon (its job and tokens), and turns off the automated action processing and database archive jobs. It also allows dev sign-in-as.");
        System.Console.WriteLine("It only runs against the configured local Docker MySQL instance (localhost:3307).");
        System.Console.Write("Continue? (y/N): ");
        var confirmation = System.Console.ReadLine();
        if (!string.Equals(confirmation, "y", StringComparison.OrdinalIgnoreCase))
        {
            System.Console.WriteLine("Cancelled.");
            return;
        }

        try
        {
            Log.Information("Starting local database clean.");
            var result = await _localDatabaseCleanService.Clean(cancellationToken);
            if (result.IsSuccess)
            {
                System.Console.WriteLine("Local database clean complete.");
            }
            else
            {
                System.Console.WriteLine($"Local database clean failed: {result.Error}");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Local database clean failed.");
            System.Console.WriteLine($"Local database clean failed: {ex.Message}");
        }
    }

    private async Task UploadExistingDump(CancellationToken cancellationToken)
    {
        var dumpPath = DumpFilePicker.PickDumpFile(_options);
        if (dumpPath is null)
        {
            return;
        }

        var destinationName = DestinationPicker.PickDestinationName(_manualUploadService.Destinations);
        if (destinationName is null)
        {
            return;
        }

        try
        {
            Log.Information("Uploading {File} to {Destination}", Path.GetFileName(dumpPath), destinationName);
            var result = await _manualUploadService.Upload(dumpPath, destinationName, cancellationToken);
            if (result.IsSuccess)
            {
                System.Console.WriteLine("Upload complete.");
            }
            else
            {
                System.Console.WriteLine($"Upload failed: {result.Error}");
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Upload failed.");
            System.Console.WriteLine($"Upload failed: {ex.Message}");
        }
    }

    private async Task ArchiveSnapshots(CancellationToken cancellationToken)
    {
        if (_snapshotArchiveService is null)
        {
            System.Console.WriteLine("Archiving needs the S3 destination, which is disabled.");
            return;
        }

        try
        {
            var leftovers = await _snapshotArchiveService.GetLeftoverInstances(cancellationToken);
            if (leftovers.Count > 0)
            {
                System.Console.WriteLine("Temporary instances left by an earlier run:");
                foreach (var leftover in leftovers)
                {
                    System.Console.WriteLine($"  {leftover}");
                }

                System.Console.Write("Delete them? (y/N): ");
                if (string.Equals(System.Console.ReadLine(), "y", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var leftover in leftovers)
                    {
                        await _snapshotArchiveService.DeleteLeftoverInstance(leftover);
                    }
                }
            }

            var snapshots = (await _snapshotArchiveService.GetManualSnapshots(cancellationToken))
                .OrderBy(x => x.CreateTime)
                .ToList();
            var unarchivable = snapshots.Where(x => !SnapshotArchiveService.CanArchive(x)).ToList();
            System.Console.WriteLine($"{snapshots.Count} manual snapshots; {unarchivable.Count} will be skipped as not MySQL:");
            foreach (var snapshot in unarchivable)
            {
                System.Console.WriteLine($"  {snapshot.Identifier} ({snapshot.Engine} {snapshot.EngineVersion})");
            }

            System.Console.Write("Snapshot identifier to archive (leave blank for all): ");
            var onlyIdentifier = System.Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(onlyIdentifier))
            {
                snapshots = snapshots.Where(x => x.Identifier == onlyIdentifier.Trim()).ToList();
                if (snapshots.Count == 0)
                {
                    System.Console.WriteLine($"No manual snapshot named '{onlyIdentifier.Trim()}'.");
                    return;
                }
            }

            System.Console.Write(
                $"Archive {snapshots.Count} snapshot(s)? Each one is restored to a temporary instance, dumped to S3, " +
                "and the instance is deleted. Snapshots themselves are never deleted. (y/N): ");
            if (!string.Equals(System.Console.ReadLine(), "y", StringComparison.OrdinalIgnoreCase))
            {
                System.Console.WriteLine("Cancelled.");
                return;
            }

            var results = await _snapshotArchiveService.ArchiveAll(snapshots, cancellationToken);

            System.Console.WriteLine();
            System.Console.WriteLine("Archive summary:");
            foreach (var result in results)
            {
                System.Console.WriteLine($"{result.SnapshotIdentifier} | {result.Outcome} | {result.Detail}");
            }

            var counts = results.GroupBy(x => x.Outcome).Select(x => $"{x.Key}: {x.Count()}");
            Log.Information("Archive run finished. {Counts}", string.Join(", ", counts));
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Archiving snapshots failed.");
            System.Console.WriteLine($"Archiving snapshots failed: {ex.Message}");
        }
    }

    private async Task ImportArchivedDump(CancellationToken cancellationToken)
    {
        if (_archivedDumpService is null)
        {
            System.Console.WriteLine("Importing an archived dump needs the S3 destination, which is disabled.");
            return;
        }

        string? localPath = null;
        try
        {
            var folders = await _archivedDumpService.GetFolders(cancellationToken);
            var folder = ArchivedDumpPicker.PickFolder(folders);
            if (folder is null)
            {
                return;
            }

            var dumps = await _archivedDumpService.GetDumpsWithTimes(folder, cancellationToken);
            var dump = ArchivedDumpPicker.PickDump(dumps);
            if (dump is null)
            {
                return;
            }

            if (dump.Object.Availability == ArchivedObjectAvailability.GlacierRestoreInProgress)
            {
                System.Console.WriteLine("The Glacier restore of this dump is still in progress. Try again later.");
                return;
            }

            if (dump.Object.Availability == ArchivedObjectAvailability.InGlacier)
            {
                System.Console.Write(
                    "This dump is in Glacier. Request a restore? It takes 3 to 5 hours, and the dump stays downloadable for " +
                    $"{ArchivedDumpService.GlacierRestoreDays} days. (y/N): ");
                if (string.Equals(System.Console.ReadLine(), "y", StringComparison.OrdinalIgnoreCase))
                {
                    await _archivedDumpService.RequestGlacierRestore(dump, cancellationToken);
                    System.Console.WriteLine("Restore requested. Run this option again once it finishes.");
                }

                return;
            }

            localPath = await _archivedDumpService.Download(dump, cancellationToken);
            await ImportDump(localPath, cancellationToken);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Importing the archived dump failed.");
            System.Console.WriteLine($"Importing the archived dump failed: {ex.Message}");
        }
        finally
        {
            //The download is unsanitized.
            if (localPath is not null)
            {
                File.Delete(localPath);
            }
        }
    }
}
