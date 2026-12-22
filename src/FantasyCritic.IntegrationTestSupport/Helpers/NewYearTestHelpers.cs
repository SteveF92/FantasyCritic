using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Helpers;

/// <summary>
/// Helpers for tests that start a league's or conference's next year, in a factory with
/// <see cref="FantasyCriticWebApplicationFactory.OpenPreviousYearForCreation"/> on.
/// </summary>
public static class NewYearTestHelpers
{
    public static async Task<(int LastYear, int NewYear)> GetYearsAsync(ApiSession session)
    {
        var openYears = (await session.League.LeagueOptionsAsync()).OpenYears;
        Assert.That(openYears, Has.Count.EqualTo(2), "This fixture opens the year before the open year, so two should be open.");
        return (openYears.Min(), openYears.Max());
    }

    public static LeagueYearSettingsRequest MultiDraftSettings(int year)
    {
        var settings = LeagueScenarios.Standard.BuildSettings(year);
        settings.Slots = LeagueSlotLists.New(8, 2, [[SlotTestHelpers.NewGame]]);
        settings.EnableBids = true;
        settings.MinimumBidAmount = 3;
        settings.UnlimitedWillNotReleaseDroppableGames = true;
        return settings;
    }

    public static IReadOnlyList<DraftSettingsRequest> DatedDrafts(int year) =>
    [
        Draft(null, new DateTimeOffset(year, 1, 15, 0, 0, 0, TimeSpan.Zero), 3, 1),
        Draft(null, new DateTimeOffset(year, 5, 1, 0, 0, 0, TimeSpan.Zero), 2, 0),
        Draft("Last Draft", new DateTimeOffset(year, 9, 1, 0, 0, 0, TimeSpan.Zero), 2, 1),
    ];

    public static DraftSettingsRequest Draft(string? name, DateTimeOffset scheduledDate, int gamesToDraft, int counterPicksToDraft) => new()
    {
        Name = name,
        ScheduledDate = scheduledDate,
        GamesToDraft = gamesToDraft,
        CounterPicksToDraft = counterPicksToDraft,
        CounterPicksMustBeFromThisDraft = true,
        StandardGameDraftOrderMode = "Snake",
        CounterPickDraftOrderMode = "Snake",
    };
}
