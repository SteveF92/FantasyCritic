using System.Collections.Generic;
using System.Linq;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.Draft;
using FantasyCritic.Lib.Enums;
using NUnit.Framework;

namespace FantasyCritic.Test.Draft;

/// <summary>
/// How many games a draft may be set to when it starts. The builder's rosters have 10 standard slots.
/// </summary>
[TestFixture]
public class StartDraftSlotTests
{
    private static IReadOnlyList<string> SlotErrors(int gamesInSecondDraft, params int[] filledSlots)
    {
        var builder = new GetDraftStatusTestBuilder().WithPublishers(filledSlots.Length);
        var scenario = builder.WithDraft(5, 0, PlayStatus.DraftFinal);
        for (var index = 0; index < filledSlots.Length; index++)
        {
            scenario.PrefillAllStandardSlots(index + 1, filledSlots[index]);
        }

        var leagueYear = scenario.WithDraft(gamesInSecondDraft, 0, PlayStatus.NotStartedDraft).Build();
        return DraftFunctions.GetStartDraftResult(leagueYear, leagueYear.Drafts[1], [], true, false, GetDraftStatusTestBuilder.CurrentDate)
            .Where(x => x.Contains("remaining"))
            .ToList();
    }

    [Test]
    public void ADraftThatFillsTheRosterCanStart() => Assert.That(SlotErrors(5, 5, 5), Is.Empty);

    [Test]
    public void ADraftWithMoreGamesThanAnyoneHasOpenCannotStart() =>
        Assert.That(SlotErrors(6, 5, 5), Has.One.Contains("only has 5 standard game slots remaining"));

    [Test]
    public void ADraftRaisedToReplaceADroppedGameCanStart() => Assert.That(SlotErrors(6, 4, 5), Is.Empty);

    [Test]
    public void ADraftRaisedPastTheDroppedGamesCannotStart() =>
        Assert.That(SlotErrors(7, 4, 5), Has.One.Contains("only has 6 standard game slots remaining"));

    [Test]
    public void GamesPickedUpBetweenDraftsDoNotStopThePlannedDraft() => Assert.That(SlotErrors(5, 7, 7), Is.Empty);
}
