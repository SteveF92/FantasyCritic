using System.Linq;
using FantasyCritic.AWS;
using FantasyCritic.Lib.Utilities;
using FantasyCritic.RdsSnapshotManager.Services;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.RdsSnapshotManagerTests;

[TestFixture]
public class ArchivedDumpFoldersTests
{
    private static ArchivedObject MakeObject(string key) => new(key, 1000, ArchivedObjectAvailability.Available);

    [Test]
    public void Build_FindsTheWorkersDumpsOutsideTheToolsPrefix()
    {
        //Built as the ArchiveDatabase job builds it.
        var instant = Instant.FromUtc(2026, 12, 13, 8, 0, 20);
        var fileName = BackupRemoteKeyBuilder.BuildFileName("fantasy-critic-rds", instant);
        var key = BackupRemoteKeyBuilder.WithPrefix("", BackupRemoteKeyBuilder.Build("fantasy-critic-rds", instant, fileName));

        var folder = ArchivedDumpFolders.Build([MakeObject(key)]).Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(folder.Path, Is.EqualTo("fantasy-critic-rds/"));
            Assert.That(folder.Dumps.Single().Name, Is.EqualTo("fantasy-critic-rds-2026-12-13-030020.sql.gz"));
            Assert.That(folder.Dumps.Single().EasternTime, Is.EqualTo(new LocalDateTime(2026, 12, 13, 3, 0, 20)));
            Assert.That(folder.Dumps.Single().Object.Key, Is.EqualTo(key));
        }
    }

    [Test]
    public void Build_GroupsDumpsFromEveryDateIntoOneFolderPerPrefix()
    {
        var folders = ArchivedDumpFolders.Build([
            MakeObject("fantasy-critic-rds/2026-12-06/fantasy-critic-rds-2026-12-06-030020.sql.gz"),
            MakeObject("fantasy-critic-rds/2026-12-13/fantasy-critic-rds-2026-12-13-030020.sql.gz"),
            MakeObject("db-dumps/fantasy-critic-rds/2026-11-28/fantasy-critic-rds-2026-11-28-232445.sql.gz"),
            MakeObject("db-dumps/rds-snapshots/before-net10/before-net10-fantasycritic.sql.gz"),
        ]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(folders.Select(x => x.Path),
                Is.EqualTo(new[] { "db-dumps/fantasy-critic-rds/", "db-dumps/rds-snapshots/", "fantasy-critic-rds/" }));
            Assert.That(folders.Select(x => x.Dumps.Count), Is.EqualTo(new[] { 1, 1, 2 }));
        }
    }

    [TestCase("")]
    [TestCase("db-dumps/")]
    public void Build_OffersOnlyTheApplicationSchemaOfAnRdsSnapshot(string prefix)
    {
        var folder = ArchivedDumpFolders.Build([
            MakeObject($"{prefix}rds-snapshots/before-net10/before-net10-fantasycritic.sql.gz"),
            MakeObject($"{prefix}rds-snapshots/before-net10/before-net10-innodb.sql.gz"),
            MakeObject($"{prefix}rds-snapshots/before-net10/manifest.json"),
        ]).Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(folder.Path, Is.EqualTo($"{prefix}rds-snapshots/"));
            Assert.That(folder.Dumps.Single().Name, Is.EqualTo("before-net10"));
            Assert.That(folder.Dumps.Single().EasternTime, Is.Null);
        }
    }

    [TestCase("old.sql.gz")]
    [TestCase("misc/old.sql.gz")]
    public void Build_PutsShallowDumpsInTheBucketRoot(string key)
    {
        var folder = ArchivedDumpFolders.Build([MakeObject(key)]).Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(folder.Path, Is.Empty);
            Assert.That(folder.Dumps.Single().Name, Is.EqualTo("old.sql.gz"));
            Assert.That(folder.Dumps.Single().EasternTime, Is.Null);
        }
    }

    [Test]
    public void Build_IgnoresObjectsThatAreNotDumps()
    {
        Assert.That(ArchivedDumpFolders.Build([MakeObject("logs/2026-12-13/access.log"), MakeObject("db-dumps/")]), Is.Empty);
    }
}
