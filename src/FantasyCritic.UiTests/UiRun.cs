using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;

namespace FantasyCritic.UiTests;

/// <summary>
/// What every UI test in the run shares: one browser, the client build it is served, and the console warnings report.
/// </summary>
[SetUpFixture]
public sealed class UiRun
{
    private static IPlaywright? _playwright;
    private static IBrowser? _browser;

    public static IBrowser Browser => _browser ?? throw new InvalidOperationException("The browser has not been launched.");
    public static string Dist { get => field ?? throw new InvalidOperationException("The client build has not been found."); private set; }
    public static ConsoleWarningsReport ConsoleWarnings { get; } = new();

    /// <summary>
    /// Each test stops before it closes its pages, in the Playwright Inspector, until Resume is pressed.
    /// </summary>
    public static bool PauseAtEnd { get; } = Environment.GetEnvironmentVariable("UI_TESTS_PAUSE") == "1";

    public static string ResultsDirectory { get; } = Path.Combine(RepositoryRoot.Find(), "src", "FantasyCritic.UiTests", "TestResults", "ui");

    [OneTimeSetUp]
    public async Task LaunchBrowser()
    {
        Dist = UiWebApplicationFactory.FindCurrentDist();
        if (Directory.Exists(ResultsDirectory))
        {
            Directory.Delete(ResultsDirectory, recursive: true);
        }

        Directory.CreateDirectory(ResultsDirectory);

        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Channel = "chrome",
            Headless = Environment.GetEnvironmentVariable("UI_TESTS_HEADED") != "1" && !PauseAtEnd,
            // Chrome can draw a tile on the GPU or on the CPU, and LCD text's coloured edges vary with where a glyph lands;
            // either way a shape or a letter can differ by a shade from one load to the next. Drawing on the CPU with grey
            // text keeps the Screenshots tests' captures the same.
            Args = ["--disable-gpu-rasterization", "--disable-lcd-text"],
        });
    }

    [OneTimeTearDown]
    public async Task CloseBrowser()
    {
        await File.WriteAllTextAsync(Path.Combine(ResultsDirectory, "console-warnings.md"), ConsoleWarnings.ToMarkdown());

        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();
    }
}
