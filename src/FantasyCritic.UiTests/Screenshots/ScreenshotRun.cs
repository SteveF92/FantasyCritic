using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace FantasyCritic.UiTests.Screenshots;

/// <summary>
/// One capture: the same page or modal, at one width, from the base build and the working tree's.
/// </summary>
public sealed record Capture(string Group, string Name, int Width, string FileName, bool InBase, bool InHead, PixelComparison? Comparison)
{
    public string Title => $"{Group} / {Name} @ {Width}";
}

/// <summary>
/// One axe rule broken on one page or modal at one width.
/// </summary>
public sealed record AxeFinding(string Group, string Name, int Width, string RuleID, string Impact, string Help, string HelpUrl, int Nodes, IReadOnlyList<string> Targets)
{
    public string Where => $"{Group} / {Name} @ {Width}";
}

/// <summary>
/// What the Screenshots tests share: where the base build is, where captures go, and the report written at the end.
/// Not a SetUpFixture, which would also clear the last run's captures when a run skips these tests.
/// </summary>
public static class ScreenshotRun
{
    private static readonly List<Capture> _captures = [];
    private static readonly List<AxeFinding> _axeFindings = [];
    private static readonly List<string> _axeScanned = [];

    public static string OutputDirectory { get; } = Path.Combine(RepositoryRoot.Find(), "src", "FantasyCritic.UiTests", "TestResults", "screenshots");

    /// <summary>
    /// The client build to compare against. Without one, the working tree's build is compared with itself, which shows
    /// whether the captures are steady.
    /// </summary>
    public static string BaseDist { get; private set; } = null!;

    public static string BaseDescription { get; private set; } = null!;

    /// <summary>
    /// Clears the last run's captures, once: the fixtures in a run share one report.
    /// </summary>
    public static void Start()
    {
        if (BaseDist is not null)
        {
            return;
        }

        var baseDist = Environment.GetEnvironmentVariable("UI_SCREENSHOTS_BASE_DIST");
        BaseDist = string.IsNullOrEmpty(baseDist) ? UiRun.Dist : baseDist;
        BaseDescription = Environment.GetEnvironmentVariable("UI_SCREENSHOTS_BASE_DESCRIPTION") ?? (string.IsNullOrEmpty(baseDist) ? "the working tree (compared with itself)" : baseDist);

        // The last run's files go, but the folders stay: a browser or Explorer window may have one open.
        foreach (var side in new[] { "base", "head", "diff" })
        {
            var directory = Directory.CreateDirectory(Path.Combine(OutputDirectory, side));
            foreach (var file in directory.EnumerateFiles())
            {
                file.Delete();
            }
        }
    }

    public static async Task WriteReportsAsync()
    {
        List<Capture> captures;
        lock (_captures)
        {
            captures = _captures.ToList();
        }

        List<AxeFinding> findings;
        List<string> scanned;
        lock (_axeFindings)
        {
            findings = _axeFindings.ToList();
            scanned = _axeScanned.ToList();
        }

        await File.WriteAllTextAsync(Path.Combine(OutputDirectory, "report.html"), ScreenshotReport.ToHtml(captures, BaseDescription));
        await File.WriteAllTextAsync(Path.Combine(OutputDirectory, "axe.md"), AxeReport.ToMarkdown(findings, scanned));
        await TestContext.Progress.WriteLineAsync($"Screenshots: {captures.Count(c => c.Comparison is { ChangedPixels: > 0 })} changed, " +
                                                  $"{captures.Count(c => !c.InBase || !c.InHead)} on one side only, {captures.Count(c => c.Comparison is { IsFaintOnly: true })} faint only, {captures.Count(c => c.Comparison is { IsSame: true })} the same. " +
                                                  $"Report: {Path.Combine(OutputDirectory, "report.html")}");
    }

    public static async Task RecordAsync(string group, string name, int width, byte[]? basePng, byte[]? headPng)
    {
        var fileName = $"{Safe(group)}.{Safe(name)}.{width}.png";
        if (basePng is not null)
        {
            await File.WriteAllBytesAsync(Path.Combine(OutputDirectory, "base", fileName), basePng);
        }

        if (headPng is not null)
        {
            await File.WriteAllBytesAsync(Path.Combine(OutputDirectory, "head", fileName), headPng);
        }

        PixelComparison? comparison = null;
        if (basePng is not null && headPng is not null)
        {
            comparison = PixelComparison.Compare(basePng, headPng);
            if (comparison.DiffPng is not null)
            {
                await File.WriteAllBytesAsync(Path.Combine(OutputDirectory, "diff", fileName), comparison.DiffPng);
            }
        }

        lock (_captures)
        {
            _captures.Add(new Capture(group, name, width, fileName, basePng is not null, headPng is not null, comparison));
        }
    }

    public static void RecordAxe(string group, string name, int width, IEnumerable<AxeFinding> findings)
    {
        lock (_axeFindings)
        {
            _axeScanned.Add($"{group} / {name} @ {width}");
            _axeFindings.AddRange(findings);
        }
    }

    private static string Safe(string name) => string.Concat(name.Select(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' ? character : '-'));
}
