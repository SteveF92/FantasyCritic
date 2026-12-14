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
    private static readonly LeagueSlot StandardSlot = new LeagueSlot(Guid.NewGuid(), false, 0, null, []);
    private static readonly LeagueSlot SecondStandardSlot = new LeagueSlot(Guid.NewGuid(), false, 1, null, []);
    private static readonly LeagueSlot CounterPickSlot = new LeagueSlot(Guid.NewGuid(), true, 0, null, []);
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
        var otherLeagueSlot = new LeagueSlot(Guid.NewGuid(), false, 0, null, []);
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

    private static LeagueSlotRequest NewSlot() => new LeagueSlotRequest(null, null, new LeagueSlotRequirementsViewModel([]));

    private static LeagueSlotRequest ExistingSlot(LeagueSlot slot) => new LeagueSlotRequest(slot.LeagueSlotID, null, new LeagueSlotRequirementsViewModel([]));
}
