using System.Globalization;
using FantasyCritic.AWS;
using FantasyCritic.RdsSnapshotManager.Services;
using NodaTime;

namespace FantasyCritic.RdsSnapshotManager.Console;

public static class ArchivedDumpPicker
{
    public static ArchivedDumpFolder? PickFolder(IReadOnlyList<ArchivedDumpFolder> folders)
    {
        if (folders.Count == 0)
        {
            System.Console.WriteLine("No dumps found in S3.");
            return null;
        }

        for (var index = 0; index < folders.Count; index++)
        {
            var folder = folders[index];
            var name = folder.Path.Length == 0 ? "(bucket root)" : folder.Path;
            var latestTime = folder.Dumps.Max(x => x.EasternTime);
            var latest = latestTime is null ? string.Empty : $" | latest {FormatDate(latestTime.Value)}";
            System.Console.WriteLine($"{index}: {name} | {folder.Dumps.Count} dump(s){latest}");
        }

        System.Console.Write("Select folder index: ");
        if (!int.TryParse(System.Console.ReadLine(), out var selected) || selected < 0 || selected >= folders.Count)
        {
            System.Console.WriteLine("Invalid selection.");
            return null;
        }

        return folders[selected];
    }

    public static ArchivedDump? PickDump(IReadOnlyList<ArchivedDump> dumps)
    {
        var sortedDumps = dumps
            .OrderBy(x => x.EasternTime is null)
            .ThenBy(x => x.EasternTime)
            .ThenBy(x => x.Name, StringComparer.Ordinal)
            .ToList();
        for (var index = 0; index < sortedDumps.Count; index++)
        {
            var dump = sortedDumps[index];
            var megabytes = dump.Object.Bytes / (1024.0 * 1024.0);
            var date = dump.EasternTime is null ? "unknown date" : FormatDate(dump.EasternTime.Value);
            System.Console.WriteLine(
                $"{index}: {dump.Name} | {date} | {megabytes:F1} MB{DescribeAvailability(dump.Object.Availability)}");
        }

        System.Console.Write("Select dump index: ");
        if (!int.TryParse(System.Console.ReadLine(), out var selected) || selected < 0 || selected >= sortedDumps.Count)
        {
            System.Console.WriteLine("Invalid selection.");
            return null;
        }

        return sortedDumps[selected];
    }

    private static string FormatDate(LocalDateTime easternTime) => easternTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string DescribeAvailability(ArchivedObjectAvailability availability) => availability switch
    {
        ArchivedObjectAvailability.Available => string.Empty,
        ArchivedObjectAvailability.InGlacier => " | in Glacier",
        ArchivedObjectAvailability.GlacierRestoreInProgress => " | Glacier restore in progress",
        _ => throw new ArgumentOutOfRangeException(nameof(availability), availability, null),
    };
}
