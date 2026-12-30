using System;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;
using static FantasyCritic.IntegrationTests.Helpers.SlotTestHelpers;

namespace FantasyCritic.IntegrationTests.Tests.League.Slots;

/// <summary>
/// Every slot option comes back as it was sent, from a new league and from an edit, for both kinds of slot.
/// </summary>
[TestFixture]
public class SlotOptionsTests : IntegrationTestBase
{
    private static readonly LeagueScenario TwoSlots = Scenario("SlotOptions", 2, 1, [], gamesToDraft: 1);

    [Test]
    public async Task CreateLeague_SavesEveryOption()
    {
        var (email, password, displayName) = NewUser();
        using var manager = new ApiSession(Factory);
        await manager.RegisterAsync(email, password, displayName);
        var year = await LeagueTestHelpers.GetOpenYearAsync(manager);
        var settings = TwoSlots.BuildSettings(year);
        settings.Slots.StandardGameSlots.Add(LeagueSlotLists.NewSlotWithEveryOption(year));
        settings.Slots.StandardGameSlots.Add(LeagueSlotLists.NewSlotWithEveryOption(year, draftNumber: 2));
        settings.Slots.CounterPickSlots.Add(LeagueSlotLists.NewSlotWithEveryOption(year));
        settings.Slots.CounterPickSlots.Add(LeagueSlotLists.NewSlotWithEveryOption(year, draftNumber: 2));
        var draft = TwoSlots.BuildDraftSettings().Single();

        var leagueID = await manager.LeagueManager.CreateLeagueAsync(new CreateLeagueRequest
        {
            LeagueName = $"TestLeague-{Guid.NewGuid():N}"[..30],
            PublicLeague = false,
            TestLeague = true,
            CustomRulesLeague = false,
            LeagueYearSettings = settings,
            Drafts = [draft, draft],
        });

        var saved = await manager.League.GetLeagueYearAsync(leagueID, year, null);
        var requested = settings.Slots.StandardGameSlots.Concat(settings.Slots.CounterPickSlots).Select(LeagueSlotLists.DescribeOptions);
        Assert.That(saved.DescribeSlotOptions(), Is.EqualTo(requested));
    }

    [Test]
    public async Task EditLeague_SavesEveryOption_AndClearsThemAgain()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, TwoSlots, NewUser);
        var before = await league.GetLeagueYearAsync();
        var newOptions = LeagueSlotLists.NewSlotWithEveryOption(league.Year);

        await EditSettingsAsync(league, s =>
        {
            CopyOptions(newOptions, s.Slots.StandardGameSlots.Last());
            CopyOptions(newOptions, s.Slots.CounterPickSlots.Last());
        });
        var edited = await league.GetLeagueYearAsync();
        await EditSettingsAsync(league, s =>
        {
            CopyOptions(LeagueSlotLists.NewSlot(), s.Slots.StandardGameSlots.Last());
            CopyOptions(LeagueSlotLists.NewSlot(), s.Slots.CounterPickSlots.Last());
        });
        var cleared = await league.GetLeagueYearAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(edited.DescribeSlotOptions(), Is.EqualTo(new[] { LeagueSlotLists.NewSlot().DescribeOptions(), newOptions.DescribeOptions(), newOptions.DescribeOptions() }));
            Assert.That(cleared.DescribeSlotOptions(), Is.EqualTo(before.DescribeSlotOptions()));
            Assert.That(cleared.Settings.Slots.StandardGameSlots.Select(s => s.LeagueSlotID), Is.EqualTo(before.Settings.Slots.StandardGameSlots.Select(s => s.LeagueSlotID)));
        }
    }

    [Test]
    public async Task EditLeague_RefusesAnInvalidOption_AndSavesNothing()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, TwoSlots, NewUser);
        var before = await league.GetLeagueYearAsync();

        var exception = Assert.ThrowsAsync<ApiException>(() => EditSettingsAsync(league, s =>
        {
            s.MinimumBidAmount = 9;
            s.Slots.StandardGameSlots.Last().SlotColor = "#12ab34";
        }));

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(exception.Response, Does.Contain("is not a valid color"));
            Assert.That(after.DescribeSlotOptions(), Is.EqualTo(before.DescribeSlotOptions()));
            Assert.That(after.Settings.MinimumBidAmount, Is.EqualTo(before.Settings.MinimumBidAmount));
        }
    }

    private static void CopyOptions(LeagueSlotRequest from, LeagueSlotRequest to)
    {
        to.SlotName = from.SlotName;
        to.SlotShortName = from.SlotShortName;
        to.SlotDescription = from.SlotDescription;
        to.SlotColor = from.SlotColor;
        to.UsesCustomScores = from.UsesCustomScores;
        to.OpensStartingWithDraftNumber = from.OpensStartingWithDraftNumber;
        to.CanBeFilledStartingOnDate = from.CanBeFilledStartingOnDate;
        to.CannotBeFilledStartingOnDate = from.CannotBeFilledStartingOnDate;
        to.Requirements = from.Requirements;
    }
}
