using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using static FantasyCritic.IntegrationTests.Helpers.SlotTestHelpers;

namespace FantasyCritic.IntegrationTests.Tests.LeagueManager;

/// <summary>
/// Setting, changing and removing a league year's own name each save it and add one entry to the league's history.
/// </summary>
[TestFixture]
public class LeagueYearNameHistoryTests : IntegrationTestBase
{
    private static readonly LeagueScenario NameScenario = Scenario("LeagueYearName", 4, 1, []);

    [Test]
    public async Task LeagueYearName_IsSetChangedAndRemoved_WithHistory()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, NameScenario, NewUser);

        var afterSet = await SaveNameAsync("First Name");
        var displayNameAfterSet = await GetDisplayNameAsync(league.Year);
        var afterResave = await SaveNameAsync("First Name");
        var afterChange = await SaveNameAsync("Second Name");
        var afterRemove = await SaveNameAsync(null);
        var displayNameAfterRemove = await GetDisplayNameAsync(league.Year);
        var displayNameOfMissingYear = await GetDisplayNameAsync(league.Year - 1);
        var leagueName = (await league.GetLeagueYearAsync()).League.LeagueName;

        var actions = await league.Manager.League.GetLeagueActionsAsync(league.LeagueID, league.Year);
        var descriptions = actions.Where(x => x.ActionType == "League Year Settings Changed").Select(x => x.Description);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(afterSet, Is.EqualTo("First Name"));
            Assert.That(afterResave, Is.EqualTo("First Name"));
            Assert.That(afterChange, Is.EqualTo("Second Name"));
            Assert.That(afterRemove, Is.Null);
            Assert.That(displayNameAfterSet, Is.EqualTo("First Name"));
            Assert.That(displayNameAfterRemove, Is.EqualTo(leagueName));
            Assert.That(displayNameOfMissingYear, Is.Null);
            Assert.That(descriptions, Is.EquivalentTo(new[]
            {
                "League Year Name changed from No Value to 'First Name'.",
                "League Year Name changed from 'First Name' to 'Second Name'.",
                "League Year Name changed from 'Second Name' to No Value.",
            }));
        }

        async Task<string?> SaveNameAsync(string? name)
        {
            var settings = (await league.Manager.League.GetLeagueYearOptionsAsync(league.LeagueID, league.Year)).ToRequest();
            await league.Manager.LeagueManager.EditLeagueYearSettingsAsync(new EditLeagueYearRequest
            {
                LeagueID = league.LeagueID,
                Year = league.Year,
                LeagueYearName = name,
                LeagueYearSettings = settings,
                FirstDraft = null,
            });
            return (await league.GetLeagueYearAsync()).Settings.LeagueYearName;
        }

        // The name Discord messages use
        async Task<string?> GetDisplayNameAsync(int year)
        {
            using var scope = Factory.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IFantasyCriticRepo>().GetLeagueYearDisplayName(new LeagueYearKey(league.LeagueID, year));
        }
    }
}
