using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FantasyCritic.IntegrationTests.Helpers;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.Conference;

/// <summary>
/// Conferences: creating one, invite links, adding a league, assigning players by dragging and locking leagues, the
/// conference manager's message, settings, and handing over league and conference management.
/// </summary>
public sealed class ConferenceTests : UiTestBase
{
    private sealed record ConferenceSetup(TestUser Manager, Guid ConferenceID, int Year, string ConferenceName, string PrimaryLeagueName, IReadOnlyList<TestUser> Players)
    {
        public string Path => $"/conference/{ConferenceID}/{Year}";
    }

    private static string UniqueName(string prefix) => $"{prefix} {Guid.NewGuid():N}"[..(prefix.Length + 9)];

    /// <summary>
    /// A conference made through the API, with the given number of players joined besides its manager.
    /// </summary>
    private async Task<ConferenceSetup> NewConferenceAsync(int players, bool plusPlayers = false)
    {
        var manager = await NewPlusUserAsync();
        var year = await LeagueTestHelpers.GetOpenYearAsync(manager.Session);
        var conferenceName = UniqueName("UI Conference");
        var primaryLeagueName = UniqueName("UI Primary");
        var conferenceID = await ConferenceFixtureBuilder.CreateAsync(manager.Session, LeagueScenarios.TwoPlayerSmall, year, conferenceName, primaryLeagueName);

        var joined = new List<TestUser>();
        for (var i = 0; i < players; i++)
        {
            var player = plusPlayers ? await NewPlusUserAsync() : await NewUserAsync();
            await ConferenceFixtureBuilder.InviteAndJoinAsync(manager.Session, player.Session, conferenceID);
            joined.Add(player);
        }

        return new ConferenceSetup(manager, conferenceID, year, conferenceName, primaryLeagueName, joined);
    }

    private static async Task<ILocator> ManagerActionAsync(IPage page, string action, string dialogTitle)
    {
        await page.GetByRole(AriaRole.Button, new() { Name = "Manager Actions" }).ClickAsync();
        await page.GetByRole(AriaRole.Menuitem, new() { Name = action }).ClickAsync();
        var dialog = Ui.Dialog(page, dialogTitle);
        await Expect(dialog).ToBeVisibleAsync();
        return dialog;
    }

    /// <summary>
    /// Submits a manager modal, waits for its request to succeed, and for the toast that comes once the page has
    /// refreshed the conference.
    /// </summary>
    private static async Task SubmitAsync(IPage page, ILocator submit, string endpoint, string toast)
    {
        var response = await page.RunAndWaitForResponseAsync(() => submit.ClickAsync(), new Regex($"/api/Conference/{endpoint}$", RegexOptions.IgnoreCase));
        Assert.That(response.Ok, Is.True, $"{endpoint} returned {response.Status}.");
        await Expect(page.GetByText(toast, new() { Exact = true })).ToBeVisibleAsync();
    }

    private static ILocator LeagueTable(IPage page) => page.GetByRole(AriaRole.Table).Filter(new() { Has = page.GetByRole(AriaRole.Columnheader, new() { Name = "League Manager" }) });

    /// <summary>
    /// Fills Create Conference's Basics and moves on to Roster, which applies the preset.
    /// </summary>
    private async Task<(IPage Page, string ConferenceName, string PrimaryLeagueName)> StartCreatingAsync()
    {
        var manager = await NewPlusUserAsync();
        var page = await NewSignedInPageAsync(manager, "/create-conference");
        var conferenceName = UniqueName("UI Conference");
        var primaryLeagueName = UniqueName("UI Primary");

        await page.Locator("#conferenceName").FillAsync(conferenceName);
        await page.Locator("#primaryLeagueName").FillAsync(primaryLeagueName);
        await page.Locator("#intendedNumberOfPlayers").FillAsync("4");
        await Ui.NextStepAsync(page, "Roster");
        return (page, conferenceName, primaryLeagueName);
    }

    [Test]
    public async Task CreateAConference()
    {
        var (page, conferenceName, primaryLeagueName) = await StartCreatingAsync();
        var heading = page.GetByRole(AriaRole.Heading, new() { Level = 1 });
        var year = Regex.Match(await heading.InnerTextAsync(), @"\d{4}").Value;

        await Ui.GoToStepAsync(page, "Review + Create");
        await page.GetByRole(AriaRole.Button, new() { Name = "Create Conference", Exact = true }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"/conference/[0-9a-f-]{{36}}/{year}$"));
        await Expect(Ui.Heading(page, conferenceName, 1)).ToBeVisibleAsync();
        await Expect(LeagueTable(page)).ToContainTextAsync(primaryLeagueName);
        await Expect(page.GetByText("Now that your conference is created, here are the next steps:")).ToBeVisibleAsync();
    }

    [Test]
    public async Task InvalidSettingsKeepNextStepOnTheirStep()
    {
        var (page, _, _) = await StartCreatingAsync();
        var standardGames = int.Parse(await page.Locator("#standardGames").InputValueAsync());

        await page.Locator("#counterPicks").FillAsync((standardGames + 1).ToString());
        await page.Locator("#counterPicks").PressAsync("Tab");
        await Ui.NextStep(page).ClickAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync("Roster");

        await page.Locator("#counterPicks").FillAsync("1");
        await page.Locator("#counterPicks").PressAsync("Tab");
        await Ui.NextStepAsync(page, "Draft");
    }

    [Test]
    public async Task ItsSavedFormIsKeptApartFromCreateLeagues()
    {
        var (page, conferenceName, _) = await StartCreatingAsync();
        var resume = page.GetByRole(AriaRole.Button, new() { Name = "Yes, bring me back to where I left off." });

        await page.GotoAsync("/create-league");
        await Expect(page.Locator("#leagueName")).ToBeVisibleAsync();
        await Expect(resume).ToHaveCountAsync(0);

        await page.GotoAsync("/create-conference");
        await resume.ClickAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync("Roster");
        await Expect(page.Locator("#conferenceName")).ToHaveValueAsync(conferenceName);
    }

    [Test]
    public async Task InviteLinksCanBeMadeDeletedAndUsed()
    {
        var conference = await NewConferenceAsync(players: 0);
        var page = await NewSignedInPageAsync(conference.Manager, conference.Path);

        var dialog = await ManagerActionAsync(page, "Invite/Remove Players", "Invite/Remove Players");
        var links = dialog.Locator("input[readonly]");
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Create Invite Link" }).ClickAsync();
        await Expect(links).ToHaveCountAsync(1);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Create Invite Link" }).ClickAsync();
        await Expect(links).ToHaveCountAsync(2);

        var deleted = await links.First.InputValueAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Delete" }).First.ClickAsync();
        await Expect(links).ToHaveCountAsync(1);
        var kept = await links.First.InputValueAsync();
        Assert.That(kept, Is.Not.EqualTo(deleted));

        var joiner = await NewUserAsync();
        var joinerPage = await NewSignedInPageAsync(joiner, new Uri(kept).PathAndQuery);
        await Expect(joinerPage.GetByText("You have been invited to join this conference.")).ToBeVisibleAsync();
        await joinerPage.GetByRole(AriaRole.Button, new() { Name = "Join Conference" }).ClickAsync();
        await Expect(joinerPage.GetByText("You have joined the conference, but your conference manager has not yet assigned you")).ToBeVisibleAsync();
    }

    [Test]
    public async Task AddALeagueThenAssignAndLockPlayers()
    {
        var conference = await NewConferenceAsync(players: 2);
        var (leagueManager, assignee) = (conference.Players[0], conference.Players[1]);
        var page = await NewSignedInPageAsync(conference.Manager, conference.Path);
        var leagueName = UniqueName("UI Second");

        var add = await ManagerActionAsync(page, "Add League to Conference", "Add League to Conference");
        await add.Locator("#newLeagueName").FillAsync(leagueName);
        await add.GetByRole(AriaRole.Combobox).SelectOptionAsync(new SelectOptionValue { Label = leagueManager.DisplayName });
        await SubmitAsync(page, add.GetByRole(AriaRole.Button, new() { Name = "Add New League" }), "AddLeagueToConference", "A new league has been added.");
        await Expect(LeagueTable(page)).ToContainTextAsync(leagueName);

        // Drag the unassigned player into the new league.
        var assign = await ManagerActionAsync(page, "Assign Players to Leagues / Lock In Leagues", "Assign Players");
        var unassigned = assign.GetByRole(AriaRole.Region, new() { Name = "Unassigned Players" }).GetByRole(AriaRole.List);
        var leagueList = assign.GetByRole(AriaRole.Region, new() { Name = leagueName }).GetByRole(AriaRole.List);
        var submit = assign.GetByRole(AriaRole.Button, new() { Name = "Assign Players to Leagues" });
        await Expect(submit).ToBeDisabledAsync();
        await Expect(unassigned).ToContainTextAsync(assignee.DisplayName);
        await Ui.DragAsync(page, unassigned.GetByText(assignee.DisplayName, new() { Exact = true }), leagueList);
        await Expect(leagueList).ToContainTextAsync(assignee.DisplayName);
        await Expect(unassigned).Not.ToContainTextAsync(assignee.DisplayName);
        await SubmitAsync(page, submit, "AssignLeaguePlayers", "Player Assignments have been updated.");

        var leagueID = Guid.Parse((await LeagueTable(page).GetByRole(AriaRole.Link, new() { Name = leagueName }).GetAttributeAsync("href"))!.Split('/')[2]);
        var leagueYear = await assignee.Session.League.GetLeagueYearAsync(leagueID, conference.Year, null);
        Assert.That(leagueYear.Players.Select(player => player.User?.UserID), Does.Contain(assignee.UserID));

        // A locked league's players stay put until it's unlocked.
        var lockRequest = new Regex("/api/Conference/SetConferenceLeagueLockStatus$", RegexOptions.IgnoreCase);
        var assignAgain = await ManagerActionAsync(page, "Assign Players to Leagues / Lock In Leagues", "Assign Players");
        var unassignedAgain = assignAgain.GetByRole(AriaRole.Region, new() { Name = "Unassigned Players" }).GetByRole(AriaRole.List);
        var leagueListAgain = assignAgain.GetByRole(AriaRole.Region, new() { Name = leagueName }).GetByRole(AriaRole.List);
        var lockLeague = assignAgain.GetByRole(AriaRole.Button, new() { Name = $"Lock {leagueName}", Exact = true });
        var unlockLeague = assignAgain.GetByRole(AriaRole.Button, new() { Name = $"Unlock {leagueName}", Exact = true });
        await page.RunAndWaitForRequestAsync(() => lockLeague.ClickAsync(), lockRequest);
        await Expect(unlockLeague).ToBeEnabledAsync();
        await Ui.DragAsync(page, leagueListAgain.GetByText(assignee.DisplayName, new() { Exact = true }), unassignedAgain);
        await Expect(leagueListAgain).ToContainTextAsync(assignee.DisplayName);
        await page.RunAndWaitForRequestAsync(() => unlockLeague.ClickAsync(), lockRequest);
        await Expect(lockLeague).ToBeEnabledAsync();
        await Ui.DragAsync(page, leagueListAgain.GetByText(assignee.DisplayName, new() { Exact = true }), unassignedAgain);
        await Expect(unassignedAgain).ToContainTextAsync(assignee.DisplayName);

        // Locking the league saves the move first.
        await SubmitAsync(page, lockLeague, "AssignLeaguePlayers", "Player Assignments have been updated.");
        await Expect(unlockLeague).ToBeEnabledAsync();
        await Expect(assignAgain.GetByRole(AriaRole.Button, new() { Name = "Assign Players to Leagues" })).ToBeDisabledAsync();
        var lockedLeagueYear = await conference.Manager.Session.League.GetLeagueYearAsync(leagueID, conference.Year, null);
        Assert.That(lockedLeagueYear.Players.Select(player => player.User?.UserID), Does.Not.Contain(assignee.UserID));
    }

    /// <summary>
    /// On a phone each player has a dropdown of the leagues in place of dragging.
    /// </summary>
    [Test]
    public async Task AssignPlayersOnAPhone()
    {
        var conference = await NewConferenceAsync(players: 2);
        var (assigned, other) = (conference.Players[0], conference.Players[1]);
        var page = await NewSignedInPageAsync(conference.Manager, conference.Path, new ViewportSize { Width = 375, Height = 812 });

        var assign = await ManagerActionAsync(page, "Assign Players to Leagues / Lock In Leagues", "Assign Players");
        var unassigned = assign.GetByRole(AriaRole.Region, new() { Name = "Unassigned Players" });
        var league = assign.GetByRole(AriaRole.Region, new() { Name = conference.PrimaryLeagueName });
        await unassigned.GetByLabel(assigned.DisplayName, new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = conference.PrimaryLeagueName });
        await Expect(league.GetByLabel(assigned.DisplayName, new() { Exact = true })).ToBeVisibleAsync();
        await Expect(unassigned.GetByLabel(assigned.DisplayName, new() { Exact = true })).ToHaveCountAsync(0);
        await Expect(unassigned.GetByLabel(other.DisplayName, new() { Exact = true })).ToBeFocusedAsync();
        await SubmitAsync(page, assign.GetByRole(AriaRole.Button, new() { Name = "Assign Players to Leagues" }), "AssignLeaguePlayers", "Player Assignments have been updated.");
        await Expect(page.GetByText("3 active players, 1 of which has not been assigned to a league.")).ToBeVisibleAsync();
    }

    [Test]
    public async Task ManagerMessageAndSettings()
    {
        var conference = await NewConferenceAsync(players: 0);
        var page = await NewSignedInPageAsync(conference.Manager, conference.Path);
        const string message = "Conference draft night is Friday.";

        var post = await ManagerActionAsync(page, "Post New Manager Message", "Post New Message to Conference");
        await post.GetByRole(AriaRole.Textbox).FillAsync(message);
        await SubmitAsync(page, post.GetByRole(AriaRole.Button, new() { Name = "Post Message" }), "PostNewConferenceManagerMessage", "New manager's message posted.");
        // A plain alert, not an announced one: the message's box holds its text and its Close button.
        var messageBox = page.GetByText(message).Locator("xpath=..");
        await Expect(messageBox).ToBeVisibleAsync();
        await page.RunAndWaitForRequestAsync(
            () => messageBox.GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync(),
            new Regex("/api/Conference/DismissManagerMessage$", RegexOptions.IgnoreCase));
        await page.ReloadAsync();
        await Expect(Ui.Heading(page, conference.ConferenceName, 1)).ToBeVisibleAsync();
        await Expect(page.GetByText(message)).ToHaveCountAsync(0);

        var settings = await ManagerActionAsync(page, "Edit Conference Settings", "Change Conference Options");
        await Expect(settings.Locator("#newConferenceName")).ToHaveValueAsync(conference.ConferenceName);
        await settings.Locator("#newConferenceName").FillAsync("UI Renamed Conference");
        await SubmitAsync(page, settings.GetByRole(AriaRole.Button, new() { Name = "Change Settings" }), "EditConference", "Conference settings have been updated.");
        await Expect(Ui.Heading(page, "UI Renamed Conference", 1)).ToBeVisibleAsync();
    }

    [Test]
    public async Task HandOverLeagueThenConferenceManagement()
    {
        // Only a Plus member can become conference manager.
        var conference = await NewConferenceAsync(players: 1, plusPlayers: true);
        var player = conference.Players[0];
        var page = await NewSignedInPageAsync(conference.Manager, conference.Path);

        var reassign = await ManagerActionAsync(page, "Reassign League Managers", "Reassign League Manager");
        await reassign.GetByRole(AriaRole.Combobox).First.SelectOptionAsync(new SelectOptionValue { Label = conference.PrimaryLeagueName });
        await reassign.GetByRole(AriaRole.Combobox).Nth(1).SelectOptionAsync(new SelectOptionValue { Label = player.DisplayName });
        await SubmitAsync(page, reassign.GetByRole(AriaRole.Button, new() { Name = "Transfer League Manager" }), "ReassignLeagueManager", "League manager has been changed.");
        await Expect(LeagueTable(page).GetByRole(AriaRole.Row).Filter(new() { HasText = conference.PrimaryLeagueName })).ToContainTextAsync(player.DisplayName);

        var promote = await ManagerActionAsync(page, "Promote New Conference Manager", "Promote New Conference Manager");
        await promote.GetByRole(AriaRole.Combobox).SelectOptionAsync(new SelectOptionValue { Label = player.DisplayName });
        await SubmitAsync(page, promote.GetByRole(AriaRole.Button, new() { Name = "Transfer Conference Manager" }), "PromoteNewConferenceManager", "You have transferred conference manager status.");
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Manager Actions" })).ToHaveCountAsync(0);
        await Expect(page.GetByText("Conference Manager:").Locator("..")).ToContainTextAsync(player.DisplayName);
    }
}
