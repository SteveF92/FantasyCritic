using System;
using System.Collections.Generic;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Web.Models.Requests.LeagueManager;
using FantasyCritic.Web.Models.RoundTrip;
using NUnit.Framework;

namespace FantasyCritic.WebTests;

[TestFixture]
public class LeagueSlotListsRequestTests
{
    private static readonly LeagueSlot StandardSlot = BuildSlot(false, 0);
    private static readonly LeagueSlot SecondStandardSlot = BuildSlot(false, 1);
    private static readonly LeagueSlot CounterPickSlot = BuildSlot(true, 0);
    private static readonly IReadOnlyList<LeagueSlot> ExistingSlots = [StandardSlot, SecondStandardSlot, CounterPickSlot];

    [Test]
    public void HasOnlyNewSlots_WithNoIDs_Succeeds()
    {
        var request = new LeagueSlotListsRequest([NewSlot(), NewSlot()], [NewSlot()]);

        Assert.That(request.HasOnlyNewSlots(), Is.True);
    }

    [Test]
    public void HasOnlyNewSlots_WithAnID_Fails()
    {
        var request = new LeagueSlotListsRequest([NewSlot()], [ExistingSlot(CounterPickSlot)]);

        Assert.That(request.HasOnlyNewSlots(), Is.False);
    }

    [Test]
    public void SlotIDsMatchExistingSlots_WithExistingAndNewSlots_Succeeds()
    {
        var request = new LeagueSlotListsRequest([ExistingSlot(SecondStandardSlot), NewSlot(), ExistingSlot(StandardSlot)], [ExistingSlot(CounterPickSlot), NewSlot()]);

        Assert.That(request.SlotIDsMatchExistingSlots(ExistingSlots).IsSuccess, Is.True);
    }

    [Test]
    public void SlotIDsMatchExistingSlots_LeavingOutAnExistingSlot_Succeeds()
    {
        var request = new LeagueSlotListsRequest([ExistingSlot(StandardSlot)], []);

        Assert.That(request.SlotIDsMatchExistingSlots(ExistingSlots).IsSuccess, Is.True);
    }

    [Test]
    public void SlotIDsMatchExistingSlots_WithARepeatedID_Fails()
    {
        var request = new LeagueSlotListsRequest([ExistingSlot(StandardSlot), ExistingSlot(StandardSlot)], [ExistingSlot(CounterPickSlot)]);

        Assert.That(request.SlotIDsMatchExistingSlots(ExistingSlots).IsFailure, Is.True);
    }

    [Test]
    public void SlotIDsMatchExistingSlots_WithAnUnknownID_Fails()
    {
        var otherLeagueSlot = BuildSlot(false, 0);
        var request = new LeagueSlotListsRequest([ExistingSlot(StandardSlot), ExistingSlot(otherLeagueSlot)], [ExistingSlot(CounterPickSlot)]);

        Assert.That(request.SlotIDsMatchExistingSlots(ExistingSlots).IsFailure, Is.True);
    }

    [Test]
    public void SlotIDsMatchExistingSlots_WithAStandardSlotInTheCounterPickList_Fails()
    {
        var request = new LeagueSlotListsRequest([ExistingSlot(StandardSlot)], [ExistingSlot(SecondStandardSlot)]);

        Assert.That(request.SlotIDsMatchExistingSlots(ExistingSlots).IsFailure, Is.True);
    }

    [Test]
    public void SlotIDsMatchExistingSlots_WithACounterPickSlotInTheStandardList_Fails()
    {
        var request = new LeagueSlotListsRequest([ExistingSlot(StandardSlot), ExistingSlot(CounterPickSlot)], []);

        Assert.That(request.SlotIDsMatchExistingSlots(ExistingSlots).IsFailure, Is.True);
    }

    private static LeagueSlot BuildSlot(bool counterPick, int slotNumber)
    {
        return new LeagueSlot(Guid.NewGuid(), counterPick, slotNumber, null, null, null, null, false, null, null, null, null, null, [], []);
    }

    private static LeagueSlotRequest NewSlot() => BuildRequest(null);

    private static LeagueSlotRequest ExistingSlot(LeagueSlot slot) => BuildRequest(slot.LeagueSlotID);

    private static LeagueSlotRequest BuildRequest(Guid? leagueSlotID)
    {
        return new LeagueSlotRequest(leagueSlotID, null, null, null, null, false, null, null, null, new LeagueSlotRequirementsViewModel(null, null, [], []));
    }
}
