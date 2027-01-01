# A league can't require a slot to be filled in the first draft

Raised 2026-12-31 by Steve, during the final client pass of the slot editor. Left for later. Found by reading the code,
not tried in a league.

## The problem

A manager can make a slot wait for a later draft, but has no way to say that players must fill a slot in the first one.

It only matters when a league has more slots than the first draft fills:

- **No spare slots, no problem.** If the first draft has as many games as there are slots open to it, players fill them
  all. That covers One Shot leagues and multi-draft leagues without pickups.
- **With slots left for pickups, nothing holds them back.** A first draft pick can go into a slot meant for a pickup, and
  the Expansion Pack slot, say, is still empty when the draft ends.

The create and renew pages make it look as though this is settled:

- The **P** button on the Draft step leaves a slot for pickups, but only the client knows that. The slot is created with
  no draft, the same as a slot for the first draft, and the server lets any draft fill it.
- The review step's **First Draft** badge shows where the manager put the slot, not something the server enforces.

Even where every slot does get filled, a player can choose to put a game in a slot it isn't eligible for
(`AllowIneligibleSlot`), so the slot is filled but not with the kind of game it asks for.

## Where

- `LeagueYear.SlotCanBeFilled` and `DraftFunctions.SlotCanBeFilledInDraft`: whether a slot is open.
- `SlotEligibilityFunctions.GetPublisherSlotAcquisitionResult`: which open slot a picked game goes into.
- `utilities/slotDrafts.ts` (`pickupDraftNumber`) and `getSlotsToCreate` in `utilities/slotAssignments.ts`: where the
  client marks a slot for pickups, and drops the mark when the league is created.
- `isForFirstDraft` in `utilities/modelPublisher.ts`: the badge.
