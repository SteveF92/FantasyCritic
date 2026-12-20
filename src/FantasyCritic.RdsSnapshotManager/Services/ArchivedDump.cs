using FantasyCritic.AWS;
using NodaTime;

namespace FantasyCritic.RdsSnapshotManager.Services;

public sealed record ArchivedDump(string Name, LocalDateTime? EasternTime, ArchivedObject Object);

//The path is from the bucket's root and ends with a slash, unless it is the root itself, which is empty.
public sealed record ArchivedDumpFolder(string Path, IReadOnlyList<ArchivedDump> Dumps);
