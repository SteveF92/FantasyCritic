using FantasyCritic.Lib.Domain;
using NUnit.Framework;

namespace FantasyCritic.Test;

[TestFixture]
public class LeagueYearDisplayNameTests
{
    [TestCase("Year Name", ExpectedResult = "Year Name")]
    [TestCase(null, ExpectedResult = "League Name")]
    [TestCase("", ExpectedResult = "League Name")]
    [TestCase("  ", ExpectedResult = "League Name")]
    public string DisplayName_PrefersTheYearsOwnName(string? leagueYearName) =>
        LeagueYear.GetDisplayName("League Name", leagueYearName);
}
