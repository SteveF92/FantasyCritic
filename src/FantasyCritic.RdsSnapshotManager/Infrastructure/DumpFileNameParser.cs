using System.Text.RegularExpressions;
using CSharpFunctionalExtensions;
using FantasyCritic.Lib.Utilities;
using NodaTime;
using NodaTime.Text;

namespace FantasyCritic.RdsSnapshotManager.Infrastructure;

public static partial class DumpFileNameParser
{
    [GeneratedRegex(@"^(?<instanceName>.+)-(?<year>\d{4})-(?<month>\d{2})-(?<day>\d{2})-(?<time>\d{6})\.sql\.gz$")]
    private static partial Regex DumpFileNamePattern();

    private static readonly LocalDateTimePattern TimestampPattern =
        LocalDateTimePattern.CreateWithInvariantCulture("yyyy-MM-dd-HHmmss");

    public static LocalDateTime? GetEasternTimeIfDumpFileName(string fileName)
    {
        var match = DumpFileNamePattern().Match(fileName);
        if (!match.Success)
        {
            return null;
        }

        var groups = match.Groups;
        var parsed = TimestampPattern.Parse($"{groups["year"].Value}-{groups["month"].Value}-{groups["day"].Value}-{groups["time"].Value}");
        return parsed.Success ? parsed.Value : null;
    }

    public static Result<string> TryBuildKey(string fileName)
    {
        var match = DumpFileNamePattern().Match(fileName);
        if (!match.Success)
        {
            return Result.Failure<string>(
                $"File name '{fileName}' does not match the expected '<instance>-yyyy-MM-dd-HHmmss.sql.gz' dump naming pattern.");
        }

        var date = new LocalDate(
            int.Parse(match.Groups["year"].Value),
            int.Parse(match.Groups["month"].Value),
            int.Parse(match.Groups["day"].Value));
        var instanceName = match.Groups["instanceName"].Value;

        return Result.Success(BackupRemoteKeyBuilder.Build(instanceName, date, fileName));
    }
}
