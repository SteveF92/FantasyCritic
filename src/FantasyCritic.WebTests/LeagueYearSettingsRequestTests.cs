using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Lib.Enums;
using FantasyCritic.Web.Models.Requests.LeagueManager;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.WebTests;

/// <summary>
/// Requests name a slot's draft by its number, and the domain by its ID.
/// </summary>
[TestFixture]
public class LeagueYearSettingsRequestTests
{
    private const int Year = 2027;
    private static readonly MasterGameTag _newGame = BuildTag("NewGame");
    private static readonly MasterGameTag _remake = BuildTag("Remake");
    private static readonly IReadOnlyDictionary<string, MasterGameTag> _tagDictionary = new[] { _newGame, _remake }.ToDictionary(x => x.Name);

    [Test]
    public void ToDomain_TurnsADraftNumberIntoThatDraftsID()
    {
        LeagueDraft[] drafts = [BuildDraft(1), BuildDraft(2)];
        var request = new LeagueYearSettingsRequest(BuildOptions(BuildSlot(false, 0), BuildSlot(false, 1, drafts[1].DraftID), BuildSlot(true, 0, drafts[0].DraftID)), drafts, Year);

        var result = request.ToDomain(drafts.ToDictionary(x => x.DraftNumber, x => x.DraftID), _tagDictionary);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.Slots.StandardGameSlots.Select(x => x.OpensStartingWithDraftNumber), Is.EqualTo(new int?[] { null, 2 }));
            Assert.That(request.Slots.CounterPickSlots.Select(x => x.OpensStartingWithDraftNumber), Is.EqualTo(new int?[] { 1 }));
            Assert.That(result.Value.StandardGameSlots.Select(x => x.OpensStartingWithDraftID), Is.EqualTo(new Guid?[] { null, drafts[1].DraftID }));
            Assert.That(result.Value.CounterPickSlots.Select(x => x.OpensStartingWithDraftID), Is.EqualTo(new Guid?[] { drafts[0].DraftID }));
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ToDomain_WithANumberThatIsNotADraft_Fails(bool counterPick)
    {
        LeagueDraft[] drafts = [BuildDraft(1), BuildDraft(2)];
        var request = new LeagueYearSettingsRequest(BuildOptions(BuildSlot(false, 0), BuildSlot(counterPick, counterPick ? 0 : 1, drafts[1].DraftID)), drafts, Year);

        var result = request.ToDomain(new Dictionary<int, Guid> { [1] = drafts[0].DraftID }, _tagDictionary);

        Assert.That(result.IsFailure ? result.Error : null, Is.EqualTo("Draft not found."));
    }

    [Test]
    public void ToDomain_KeepsEverySlotSetting()
    {
        var slot = new LeagueSlot(Guid.NewGuid(), false, 0, "Indie Darling", "IND", "A small game with a big heart", "aabbcc", true, null,
            new LocalDate(Year, 1, 1), new LocalDate(Year, 2, 2), new LocalDate(Year, 3, 3), new LocalDate(Year, 4, 4), [_newGame], [_remake]);
        var request = new LeagueYearSettingsRequest(BuildOptions(slot), [BuildDraft(1)], Year);

        var result = request.ToDomain(new Dictionary<int, Guid>(), _tagDictionary);

        Assert.That(GetSettings(result.Value.StandardGameSlots.Single()), Is.EqualTo(GetSettings(slot)));
    }

    // Last year's drafts keep their numbers when one is deleted, but the new year's drafts are numbered by their order.
    [Test]
    public void ToNewLeagueYear_AfterADraftWasDeleted_TiesTheSlotToTheSameDraft()
    {
        LeagueDraft[] lastYearsDrafts = [BuildDraft(1), BuildDraft(3)];
        var options = BuildOptions(BuildSlot(false, 0), BuildSlot(false, 1, lastYearsDrafts[1].DraftID));
        var request = new LeagueYearSettingsRequest(options, lastYearsDrafts, Year);
        var draftRequests = lastYearsDrafts.Select(x => new DraftSettingsRequest(x.Name, null, 1, 0, false, "Snake", "Snake")).ToList();

        var result = request.ToNewLeagueYear(draftRequests, _tagDictionary);

        Assert.That(result.IsSuccess, Is.True, result.IsFailure ? result.Error : null);
        var newDrafts = result.Value.Drafts;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(newDrafts.Select(x => x.DraftID).Intersect(lastYearsDrafts.Select(x => x.DraftID)), Is.Empty);
            Assert.That(result.Value.LeagueYearParameters.StandardGameSlots.Select(x => x.OpensStartingWithDraftID),
                Is.EqualTo(new Guid?[] { null, newDrafts[1].DraftID }));
        }
    }

    [Test]
    public void ToNewLeagueYear_WithASlotTiedToADraftThatWasTakenOut_Fails()
    {
        LeagueDraft[] lastYearsDrafts = [BuildDraft(1), BuildDraft(2)];
        var options = BuildOptions(BuildSlot(false, 0), BuildSlot(false, 1, lastYearsDrafts[1].DraftID));
        var request = new LeagueYearSettingsRequest(options, lastYearsDrafts, Year);

        var result = request.ToNewLeagueYear([new DraftSettingsRequest("Initial Draft", null, 1, 0, false, "Snake", "Snake")], _tagDictionary);

        Assert.That(result.IsFailure ? result.Error : null, Is.EqualTo("Draft not found."));
    }

    private static object GetSettings(LeagueSlot slot)
    {
        return (slot.CounterPick, slot.SlotNumber, slot.SlotName, slot.SlotShortName, slot.SlotDescription, slot.SlotColor, slot.UsesCustomScores,
            Dates: (slot.CanBeFilledStartingOnDate, slot.CannotBeFilledStartingOnDate, slot.MustBeReleasedAfterOrOnDate, slot.MustBeReleasedBeforeOrOnDate),
            RequiredTags: string.Join(",", slot.RequiredTags.Select(x => x.Name)), BannedTags: string.Join(",", slot.BannedTags.Select(x => x.Name)));
    }

    private static LeagueSlot BuildSlot(bool counterPick, int slotNumber, Guid? opensStartingWithDraftID = null)
    {
        return new LeagueSlot(Guid.NewGuid(), counterPick, slotNumber, null, null, null, null, false, opensStartingWithDraftID, null, null, null, null, [], []);
    }

    private static LeagueDraft BuildDraft(int draftNumber)
    {
        return new LeagueDraft(Guid.NewGuid(), new LeagueYearKey(Guid.NewGuid(), Year), draftNumber, $"Draft {draftNumber}", null, 1, 0, false,
            DraftOrderMode.Snake, DraftOrderMode.Snake, false, PlayStatus.NotStartedDraft, [], null);
    }

    private static MasterGameTag BuildTag(string name)
    {
        return new MasterGameTag(name, name, name, new MasterGameTagType("RemakeLevel"), false, false, "", [], "");
    }

    private static LeagueOptions BuildOptions(params IReadOnlyList<LeagueSlot> slots)
    {
        return new LeagueOptions(0, 0, 0, false, false, false, false, 0, true, [], slots,
            PickupSystem.SemiPublicBiddingSecretCounterPicks, ScoringSystem.GetDefaultScoringSystem(Year), TradingSystem.Standard,
            TiebreakSystem.LowestProjectedPoints, ReleaseSystem.MustBeReleased, IneligibleGameSystem.CaseByCase, new AnnualDate(12, 1), null, false);
    }
}
