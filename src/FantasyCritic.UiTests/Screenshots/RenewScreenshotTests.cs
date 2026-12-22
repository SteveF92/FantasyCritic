using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Screenshots;

/// <summary>
/// Renew League, Renew Conference, and Create League offering a league to renew, from both builds. They need a league and a conference made in the year before the
/// open one, so this fixture's apps open that year too, which would change other pages if they were captured here.
/// </summary>
[Explicit("Run through scripts/Compare-Screenshots.ps1.")]
public sealed class RenewScreenshotTests : ScreenshotTestBase
{
    /// <summary>
    /// The steps after Basics, each reached with Next Step on last year's rules.
    /// </summary>
    private static readonly string[] StepParams = ["roster", "draft", "in-season", "advanced", "review"];

    private static readonly PageState[] States =
    [
        new("same-rules", page => StartAsync(page, Ui.SameRules)),
        new("fresh-start", page => StartAsync(page, Ui.FreshStart)),
        .. StepParams.Select((step, index) => new PageState($"step-{step}", page => GoThroughStepsAsync(page, index + 1))),
    ];

    private Guid _managerUserID;
    private Guid _leagueID;
    private Guid _conferenceID;

    protected override UiWebApplicationFactory CreateFactory(string dist) => new(dist) { OpenPreviousYearForCreation = true };

    [OneTimeSetUp]
    public async Task CreateData()
    {
        var manager = await NewPlusUserAsync();
        _managerUserID = manager.UserID;
        var (lastYear, _) = await NewYearTestHelpers.GetYearsAsync(manager.Session);

        // The league has both legacy settings, for their callouts on Advanced Settings.
        var legacySettings = NewYearTestHelpers.MultiDraftSettings(lastYear);
        legacySettings.ScoringSystem = "HalfBonus";
        legacySettings.IneligibleGameSystem = "CaseByCase";
        _leagueID = await manager.Session.LeagueManager.CreateLeagueAsync(new CreateLeagueRequest
        {
            LeagueName = "Screenshot League",
            PublicLeague = false,
            TestLeague = false,
            CustomRulesLeague = false,
            LeagueYearSettings = legacySettings,
            Drafts = NewYearTestHelpers.DatedDrafts(lastYear).ToList(),
        });
        _conferenceID = await manager.Session.Conference.CreateConferenceAsync(new CreateConferenceRequest
        {
            ConferenceName = "Screenshot Conference",
            PrimaryLeagueName = "Screenshot Primary League",
            CustomRulesConference = false,
            LeagueYearSettings = NewYearTestHelpers.MultiDraftSettings(lastYear),
            Drafts = NewYearTestHelpers.DatedDrafts(lastYear).ToList(),
        });
    }

    [Test]
    public Task RenewLeague() => CaptureAsync("renew-league", $"/renew-league/{_leagueID}", _managerUserID, states: States);

    [Test]
    public Task CreateLeagueWithALeagueToRenew() => CaptureAsync("create-league-with-one-to-renew", "/create-league", _managerUserID);

    [Test]
    public Task RenewConference() => CaptureAsync("renew-conference", $"/renew-conference/{_conferenceID}", _managerUserID, states: States);

    /// <summary>
    /// Answers the rules question on a form with nothing saved, so an earlier state doesn't bring up the resume question.
    /// </summary>
    private static async Task StartAsync(IPage page, string rules)
    {
        await page.EvaluateAsync("() => localStorage.clear()");
        await page.ReloadAsync();
        await Ui.ChooseRulesAsync(page, rules);
    }

    private static async Task GoThroughStepsAsync(IPage page, int stepsAfterBasics)
    {
        await StartAsync(page, Ui.SameRules);
        foreach (var step in StepParams.Take(stepsAfterBasics))
        {
            var keepLegacySettings = page.Locator("#keepLegacySettings");
            if (step == "review" && await keepLegacySettings.CountAsync() > 0)
            {
                await keepLegacySettings.ClickAsync();
            }

            await Ui.NextStep(page).ClickAsync();
            await Expect(page).ToHaveURLAsync(new Regex($"step={step}$"));
        }
    }
}
