using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Lib.Enums;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.Test;

[TestFixture]
public class LeagueOptionsTests
{
    private static readonly MasterGameTag _newGame = BuildTag("NewGame", "New Game");
    private static readonly MasterGameTag _remake = BuildTag("Remake", "Remake");
    private static readonly Instant _timestamp = Instant.FromUtc(2026, 10, 25, 12, 0);

    [Test]
    public void WithNewDraftOptions_AddingRegularSlots_LeavesExistingSlotsWhereTheyAre()
    {
        var regularSlots = BuildRegularSlots(6);
        var firstSpecial = new LeagueSlot(Guid.NewGuid(), false, 6, null, [_newGame]);
        var secondSpecial = new LeagueSlot(Guid.NewGuid(), false, 7, null, [_newGame]);
        List<LeagueSlot> existingSlots = [.. regularSlots, firstSpecial, secondSpecial];
        var options = BuildLeagueOptions(existingSlots);
        var newSlots = BuildRegularSlots(5);

        var changes = options.WithNewDraftOptions(BuildParameters(newSlots, []), _timestamp);

        var standardSlots = changes!.NewLeagueOptions.LeagueSlots.Where(x => !x.CounterPick).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(standardSlots.Select(x => x.SlotNumber), Is.EqualTo(Enumerable.Range(0, 13)));
            Assert.That(standardSlots.Take(8).Select(x => x.LeagueSlotID), Is.EqualTo(existingSlots.Select(x => x.LeagueSlotID)),
                "Existing slots, special ones included, keep their IDs and numbers.");
            Assert.That(standardSlots.Skip(8).Select(x => x.LeagueSlotID), Is.EqualTo(newSlots.Select(x => x.LeagueSlotID)),
                "New slots go after the existing ones.");
            Assert.That(standardSlots.Skip(6).Take(2).Select(x => x.RequiredTags.Single()), Is.All.EqualTo(_newGame));
            Assert.That(standardSlots.Skip(8).Select(x => x.IsSpecial), Is.All.False);
        }
    }

    [Test]
    public void WithNewDraftOptions_AddingSlots_AppendsThemInTheOrderGiven()
    {
        var regularSlots = BuildRegularSlots(2);
        var existingSpecial = new LeagueSlot(Guid.NewGuid(), false, 2, null, [_newGame]);
        var options = BuildLeagueOptions([.. regularSlots, existingSpecial]);
        var parameters = BuildParameters([
            new LeagueSlot(Guid.NewGuid(), false, 0, null, []),
            new LeagueSlot(Guid.NewGuid(), false, 1, null, [_remake]),
        ], []);

        var changes = options.WithNewDraftOptions(parameters, _timestamp);

        var standardSlots = changes!.NewLeagueOptions.LeagueSlots.Where(x => !x.CounterPick).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(standardSlots.Select(x => x.RequiredTags.SingleOrDefault()?.Name), Is.EqualTo(new[] { null, null, "NewGame", null, "Remake" }));
            Assert.That(standardSlots.Select(x => x.SlotNumber), Is.EqualTo(Enumerable.Range(0, 5)));
            Assert.That(standardSlots[2].LeagueSlotID, Is.EqualTo(existingSpecial.LeagueSlotID));
        }
    }

    [Test]
    public void WithNewDraftOptions_AddingCounterPickSlots_AppendsThemAndLeavesStandardSlotsAlone()
    {
        var standardSlots = BuildRegularSlots(3);
        var counterPick = new LeagueSlot(Guid.NewGuid(), true, 0, null, []);
        var options = BuildLeagueOptions([.. standardSlots, counterPick]);

        var changes = options.WithNewDraftOptions(BuildParameters([], [new LeagueSlot(Guid.NewGuid(), true, 0, null, [])]), _timestamp);

        var newSlots = changes!.NewLeagueOptions.LeagueSlots;
        var counterPickSlots = newSlots.Where(x => x.CounterPick).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(newSlots.Where(x => !x.CounterPick).Select(x => (x.LeagueSlotID, x.SlotNumber)),
                Is.EqualTo(standardSlots.Select(x => (x.LeagueSlotID, x.SlotNumber))));
            Assert.That(counterPickSlots.Select(x => x.SlotNumber), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(counterPickSlots[0].LeagueSlotID, Is.EqualTo(counterPick.LeagueSlotID));
        }
    }

    [Test]
    public void WithNewDraftOptions_WithNoNewSlots_ReturnsNoChanges()
    {
        var options = BuildLeagueOptions([.. BuildRegularSlots(2), new LeagueSlot(Guid.NewGuid(), false, 2, null, [_newGame])]);

        var changes = options.WithNewDraftOptions(BuildParameters([], []), _timestamp);

        Assert.That(changes, Is.Null);
    }

    [Test]
    public void CopyForNewLeagueYear_GivesEverySlotANewID_AndKeepsTheRestOfTheSlot()
    {
        List<LeagueSlot> slots =
        [
            .. BuildRegularSlots(2),
            new LeagueSlot(Guid.NewGuid(), false, 2, "Indie Darling", [_newGame, _remake]),
            new LeagueSlot(Guid.NewGuid(), true, 0, null, []),
        ];
        var options = BuildLeagueOptions(slots);

        var copy = options.CopyForNewLeagueYear(2027);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(copy.LeagueSlots.Select(x => x.LeagueSlotID).Intersect(slots.Select(x => x.LeagueSlotID)), Is.Empty);
            Assert.That(copy.LeagueSlots.Select(x => x.LeagueSlotID).Distinct().Count(), Is.EqualTo(slots.Count));
            Assert.That(copy.LeagueSlots.Select(x => (x.CounterPick, x.SlotNumber, x.SlotName, Tags: string.Join(",", x.RequiredTags.Select(t => t.Name)))),
                Is.EqualTo(options.LeagueSlots.Select(x => (x.CounterPick, x.SlotNumber, x.SlotName, Tags: string.Join(",", x.RequiredTags.Select(t => t.Name))))));
        }
    }

    [TestCase("Standard")]
    [TestCase("HalfBonus")]
    [TestCase("LinearPositive")]
    public void CopyForNewLeagueYear_KeepsTheLeaguesScoringSystem_WhenTheDefaultChangesIn2027(string scoringSystem)
    {
        var options = BuildLeagueOptions(BuildRegularSlots(2), ScoringSystem.GetScoringSystem(scoringSystem));

        var copy = options.CopyForNewLeagueYear(2027);

        Assert.That(copy.ScoringSystem.Name, Is.EqualTo(scoringSystem));
    }

    private static List<LeagueSlot> BuildRegularSlots(int count)
    {
        return Enumerable.Range(0, count).Select(x => new LeagueSlot(Guid.NewGuid(), false, x, null, [])).ToList();
    }

    private static CreateLeagueDraftParameters BuildParameters(IReadOnlyList<LeagueSlot> additionalStandardGameSlots, IReadOnlyList<LeagueSlot> additionalCounterPickSlots)
    {
        return new CreateLeagueDraftParameters(new LeagueYearKey(Guid.NewGuid(), 2026), "Second Draft", null, 0, 0, false, DraftOrderMode.Snake, DraftOrderMode.Snake, additionalStandardGameSlots, additionalCounterPickSlots);
    }

    private static MasterGameTag BuildTag(string name, string readableName)
    {
        return new MasterGameTag(name, readableName, name, new MasterGameTagType("RemakeLevel"), false, false, "", [], "");
    }

    private static LeagueOptions BuildLeagueOptions(IReadOnlyList<LeagueSlot> slots, ScoringSystem? scoringSystem = null)
    {
        return new LeagueOptions(
            5, 1, 0,
            false, false, false, false,
            0, false,
            [], slots,
            PickupSystem.SemiPublicBiddingSecretCounterPicks,
            scoringSystem ?? ScoringSystem.GetDefaultScoringSystem(2026),
            TradingSystem.Standard,
            TiebreakSystem.LowestProjectedPoints,
            ReleaseSystem.MustBeReleased,
            IneligibleGameSystem.CaseByCase,
            new AnnualDate(12, 1),
            null,
            false);
    }
}
