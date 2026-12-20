using FantasyCritic.AWS;
using FantasyCritic.Lib.Utilities;
using FantasyCritic.RdsSnapshotManager.Infrastructure;

namespace FantasyCritic.RdsSnapshotManager.Services;

public static class ArchivedDumpFolders
{
    private const string DumpExtension = ".sql.gz";

    //Every dump is uploaded into a subfolder of its own date or snapshot, so the folder worth choosing is the one above that.
    public static IReadOnlyList<ArchivedDumpFolder> Build(IReadOnlyList<ArchivedObject> objects)
    {
        Dictionary<string, List<ArchivedDump>> dumpsByFolder = [];
        foreach (var archivedObject in objects.Where(x => x.Key.EndsWith(DumpExtension, StringComparison.Ordinal)))
        {
            var folder = GetParent(GetParent(archivedObject.Key));
            var dump = BuildDump(folder, archivedObject);
            if (dump is null)
            {
                continue;
            }

            if (!dumpsByFolder.TryGetValue(folder, out var dumps))
            {
                dumps = [];
                dumpsByFolder.Add(folder, dumps);
            }

            dumps.Add(dump);
        }

        return dumpsByFolder
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => new ArchivedDumpFolder(x.Key, x.Value))
            .ToList();
    }

    public static bool HoldsRdsSnapshots(string folderPath) =>
        ("/" + folderPath).EndsWith("/" + SnapshotArchiveNames.FolderPrefix, StringComparison.Ordinal);

    private static ArchivedDump? BuildDump(string folder, ArchivedObject archivedObject)
    {
        if (!HoldsRdsSnapshots(folder))
        {
            var fileName = archivedObject.Key[(archivedObject.Key.LastIndexOf('/') + 1)..];
            return new ArchivedDump(fileName, DumpFileNameParser.GetEasternTimeIfDumpFileName(fileName), archivedObject);
        }

        var keyFromSnapshotsFolder = archivedObject.Key[(folder.Length - SnapshotArchiveNames.FolderPrefix.Length)..];
        var snapshotIdentifier = SnapshotArchiveNames.GetSnapshotIdentifierIfApplicationSchemaKey(keyFromSnapshotsFolder);
        return snapshotIdentifier is null ? null : new ArchivedDump(snapshotIdentifier, null, archivedObject);
    }

    private static string GetParent(string path)
    {
        var lastSlash = path.TrimEnd('/').LastIndexOf('/');
        return path[..(lastSlash + 1)];
    }
}
