using System;
using System.Collections.Generic;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Identity;
using NUnit.Framework;

namespace FantasyCritic.Test;

/// <summary>
/// The year that links to a league, such as Home's, open it on.
/// </summary>
[TestFixture]
public class LeagueActiveYearTests
{
    [TestCaseSource(nameof(Leagues))]
    public int ActiveYear(params MinimalLeagueYearInfo[] years)
    {
        var league = new League(Guid.NewGuid(), "Test League", FantasyCriticUser.GetFakeUser().ToMinimal(), null, null, years, true, false, false, false, 0);
        return league.ActiveYear;
    }

    private static IEnumerable<TestCaseData> Leagues()
    {
        yield return Case("The old year until the new one's draft starts", 2026, Year(2026, started: true), Year(2027));
        yield return Case("The new year once its draft starts", 2027, Year(2026, started: true), Year(2027, started: true));
        yield return Case("The new year once the old one is finished", 2027, Year(2026, finished: true, started: true), Year(2027));
        yield return Case("The finished year when there is no new one", 2026, Year(2025, finished: true, started: true), Year(2026, finished: true, started: true));
        yield return Case("A league's first year before its draft", 2026, Year(2026));
        yield return Case("The last year played when a later one finished without a draft", 2025, Year(2025, finished: true, started: true), Year(2026, finished: true));
        yield return Case("The latest year when none was ever played", 2026, Year(2025, finished: true), Year(2026, finished: true));
        yield return Case("The newly created year if a league drafts in 2025, creates the year for 2026 but never drafts, then creates 2027 but hasn't drafted yet.", 2027, Year(2025, started: true, finished: true), Year(2026), Year(2027));
    }

    private static TestCaseData Case(string name, int expected, params MinimalLeagueYearInfo[] years) =>
        new TestCaseData(new object[] { years }).Returns(expected).SetName(name);

    private static MinimalLeagueYearInfo Year(int year, bool finished = false, bool started = false) => new MinimalLeagueYearInfo(year, finished, started);
}
