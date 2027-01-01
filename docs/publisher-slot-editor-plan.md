# Publisher slots in the API and a slot editor

**Status: done** (2027-01-01). Merged into main in `ffed7c8d1`. The second piece of work below, the new kinds of slot
requirement, was built on the same branch without a plan of its own; see [What came after](#what-came-after).

## Context

[The publisher slot plan](publisher-slot-plan.md) moved the database and Lib to league slots: one row per slot per
league year, with an ID, a counter-pick flag, a number, an optional name and required tags. It deliberately kept the Web
API contract the same, so the Vue 2 client didn't have to change. The Web layer converts the client's "standard game
count + counter pick count + special slots by position" to and from slots, and on a settings edit
`EditLeagueYearRequest.ReconcileOldAndNewSlots` guesses which existing rows the requested slots correspond to.

The client is now Vue 3 and TypeScript, with a generated client, and there are integration and UI tests. So the slot
model can go all the way to the client. This plan does that and gives managers a slot editor in place of the count
inputs.

This is the first of two pieces of work:

1. **This plan:** no counts in any request; everything is slots. A slot editor on the create and edit pages, with a
   model publisher that shows the roster as it is being built.
2. **Later:** more kinds of slot requirement: banned tags, counter-pick slots with tags, release-date windows, and slots
   reserved for a given draft (a manager sets the whole roster at the start of the year, and the slots for a later
   draft show as locked, reserved for that draft). Nothing here builds them, but nothing here should get in their way.

### Decisions

- **Three types** (decided 2026-12-10, written ahead of Step 1):
  - `RoundTrip/LeagueSlotRequirementsViewModel`: what a slot requires, `requiredTags` for now. It is the one part that
    means the same in both directions, and the one #2 grows, so it is its own type.
  - `Responses/LeagueSlotViewModel`: `leagueSlotID` (never null), `counterPick`, `slotNumber`, `slotName`,
    `requirements`. Response only, so fields only the server knows can go on it later, such as how many publishers
    have a game in the slot.
  - `Requests/LeagueManager/LeagueSlotRequest`: `leagueSlotID` (null for a slot not saved yet), `counterPick`,
    `slotName`, `requirements`. No slot number. The client copies a `LeagueSlotViewModel` into one with no mapping, since
    `requirements` is the same type on both sides.
  - Rejected: one round-trip slot type, which would make the ID nullable for every reader of a response; a base class,
    which nothing in `Models/` uses and which couldn't hold the ID anyway.
- **The request is one ordered list of slots** (`slots: []`), not `existingSlots` plus `newSlots`. The order of the
  slots is part of what the manager edits. In one list it is structural: the list order is the display order within
  each kind, and the server assigns the slot numbers, so a request can't number two slots alike or leave a gap. Two
  lists would have to carry slot numbers to say where a new slot sits among the existing ones, and the server would have
  to refuse bad numbering. The client holds one ordered array either way.
  - The server mints the IDs of new slots. The client never sends a new Guid.
  - Any ID sent must be one of that league year's slots, and appear only once, or the request is refused. A create
    request with any ID is refused.
  - An existing slot left out of the list is deleted. If publishers have games in it, `SlotAssignmentFunctions` moves
    them, as it does today. A roster smaller than some publisher's game count is still refused up front.
  - Create league and create conference send the same list, with every ID null.
  - `ReconcileOldAndNewSlots` and `SpecialGameSlotViewModel` are deleted. The edit carries identity, so there is
    nothing to guess.
- **Special slots can go anywhere.** D3's "special slots stay last" rule goes, along with the reordering in
  `LeagueOptions.WithNewDraftOptions`. The editor may suggest putting them last, but it doesn't have to be last.
- **Counts that describe a draft stay.** `GamesToDraft` and `CounterPicksToDraft` are about the draft, not the roster.
- **Create draft sends the full resulting slot list** (existing IDs plus new null-ID rows), through the same editor,
  rather than a list of slots to append. That way the manager places the new slots, and "reserved for draft X" later
  has a natural home.
- **Reorder is keyed by `LeagueSlotID`**, not slot number. Only standard games move, as today, but the request no
  longer rules out counter picks.
- **Read models carry slots.** `PublisherSlotViewModel` carries a `LeagueSlotViewModel` in place of `SlotNumber`,
  `OverallSlotNumber` and `SpecialSlot`. `PublisherGameViewModel` gets a nullable `leagueSlotID` in place of
  `SlotNumber` (null for former games, which fixes the TODO about the `0`). `SpecialSlotPosition` goes away.
  `slotInfo` (`PublisherSlotRequirementsViewModel`) is a search aid derived from the slots and stays.
- **Counts are worked out on the client.** `LeagueYearSettingsResponse` loses `StandardGames`, `CounterPicks` and
  `SpecialGameSlots`. The bid forms, `leagueOptionsModal`, `minimalPlayerGameTable` and the rest count slots through
  one shared helper. Lib keeps its derived counts (`LeagueOptions.StandardGames` and friends), since they're derived
  there anyway.
- **The model publisher is the real component.** The create and edit pages show `minimalPlayerGameTable` fed with a
  publisher built on the client from the options being edited, with placeholder data such as the publisher's name.
- **Leave room for the requirements to grow.** A slot's requirements live in `LeagueSlotRequirementsViewModel`, so new
  kinds of requirement are added there rather than reshaping the slot types. Build the editor so that a counter-pick row is the same
  component as a standard row, even though counter-pick rows can't have tags yet. `HasSpecialSlots` (which changes
  projected scoring for ineligible games) will have to mean "has restricted slots" once restrictions aren't only tags.
  Note that in the code, don't build it. The same goes for compaction, which checks `HasSpecialSlots`: it has to
  become "every standard slot is interchangeable".

### Why break-first again

Step 1 changes the contract on the server and regenerates the clients. The C# build then lists every server and test
use, and `npm run type-check` lists every client use, the way warnings-as-errors did for the database step. Steps 1 and
2 are committed with the client's type-check failing on purpose.

## Workflow

- Branch: `slot-editor`, off main.
- Commit this plan first, and again whenever it's revised.
- One step at a time: build, test, commit, then stop for review.
- New words the site shows use the `STEVEWRITES` marker, listed in the reply (see CLAUDE.md). That includes the model
  publisher's placeholder name and any text on the editor.

## Status

| Step | State |
|---|---|
| 0 Close out the old plan | Done. The `MakeSlotsConsistent` job stays. |
| 1 Server contract | Done, with changes from the plan (see "How it came out"). |
| 2 Client read side | Done. |
| 3 A table that can render outside the League page | Done. |
| 4 Slot editor and model publisher | Done: the slot editor on the Roster step (`d6b001c56`), the model publisher through [the stepper plan](create-league-stepper-plan.md). |
| 5 Manage Drafts | Done. Part 2 ended with a new draft's slots being added on Edit League instead. |
| 6 Tests and screenshots | The test projects build on the slot lists, and the unit and integration tests pass (`fb4cd9754`). The full run on 2026-12-22 passed, apart from the Discord Bot page's contrast failures, which main has too. So did the one on 2027-01-01, after the merge. |

The order of what's left, this plan's steps and the stepper plan's together, is in
[the stepper plan](create-league-stepper-plan.md#whats-left-in-order).

---

## Step 0: Close out the old plan

- Bring `publisher-slot-plan.md` up to date: Steps 3 to 5 are done, merged in `d812a6495` (2026-10-27). Point to this
  plan as what comes next.
- In the review notes, tick D1 (implemented as `ReconcileOldAndNewSlots`, which this plan deletes) and D5 (decided and
  implemented as `CopyForNewLeagueYear`).
- S10: the `MakeSlotsConsistent` job stays, runnable, and its history is never deleted. Compaction was kept, so the
  job's premise had changed. See S10 in the review notes.

Done: docs only, in `9cec4fa50` and the commit after it.

## Step 1: Server contract

- The three slot types from the decisions above already exist, unused. Put them to work.
- `LeagueYearSettingsRequest` and `LeagueYearSettingsResponse`: `LeagueSlots` in place of `StandardGames`,
  `CounterPicks` and `SpecialGameSlots`. `IsValid` loses the "more special slots than games" check and keeps "every
  special slot lists a tag", now as "a slot's tags aren't empty when given". The `[Range(1, 50)]` and `[Range(0, 50)]`
  limits become limits on the number of slots of each kind. `ToDomain` numbers the slots from the list order.
- `EditLeagueYearRequest.ToDomain` checks that every given ID is one of the existing slots, mints IDs for the rest, and
  deletes `ReconcileOldAndNewSlots`.
- `CreateLeagueRequest` and `CreateConferenceRequest`: "total games to draft can't exceed standard games" counts
  standard slots. Every ID must be null.
- `CreateLeagueDraftRequest`: the full slot list in place of `AdditionalStandardGames`, `AdditionalCounterPicks` and
  `NewSpecialGameSlots`. In Lib, `CreateLeagueDraftParameters` takes the slot list, and `WithNewDraftOptions` takes it as
  it is, with no reordering. `RequestedNewDraftSlot` goes.
- `ReorderPublisherGamesRequest`: `Dictionary<Guid, Guid?>`, slot ID to game ID. `MapDesiredSlotStates` looks up slots
  by ID.
- `PublisherSlotViewModel` and `PublisherGameViewModel` as in the decisions. `PublisherViewModel`'s former-game slots
  stop numbering themselves after the last overall slot number; the client orders them after the current ones.
- In Lib, delete `LeagueSlot.GetOverallSlotNumber` and `GetSpecialSlotPosition` if nothing else uses them.
- Compact in the two places that leave gaps today. A manager in a league without special slots should never have to
  think about moving games, since every slot is the same. The repo already compacts after a game is removed (full
  removal, manager removal, super drop, trades, action processing), which is why the snapshot of 2026-12-06 has no
  gaps among 9,780 such publishers for 2026. Two paths don't:
  - a settings edit whose new slots have no special slot compacts every publisher, closing the gaps that were allowed
    while the league had one;
  - `ResetDraft` compacts the publishers who lost games.
- Regenerate the API clients. Update `IntegrationTestSupport` (`LeagueScenario`, `SlotTestHelpers`,
  `LeagueYearSettingsResponseExtensions`): a test helper may still take "N standard games" for convenience and build the
  list itself. Update the integration tests until they build, and replace the reconcile tests with ID tests: an
  unchanged list keeps every ID, a removed row is deleted and its games move, an unknown ID is refused, and a special
  slot can sit mid-roster and stays there. Add tests for the two new compactions: removing a league's last special slot
  closes a publisher's gaps, and resetting a later draft leaves no gap behind a pickup.

Done when the solution builds with zero warnings, the unit tests pass, and the integration tests pass (apart from the
December counter-pick-deadline ones). The client's type-check fails, which is the inventory for Steps 2 and 4.

How it came out (checked against the code 2026-12-20):

- Requests and responses carry two lists, `standardGameSlots` and `counterPickSlots` (`LeagueSlotListsRequest`,
  `LeagueSlotListsViewModel`), rather than one ordered list with a counter-pick flag on each slot. `LeagueSlotRequest`
  has no `counterPick`; the list it's in says which kind it is.
- `CreateLeagueDraftRequest` took `additionalSlots`, the new slots to add, rather than the full resulting list. Since
  2026-12-30 it takes no slots (Step 5, part 2).
- `ReorderPublisherGamesRequest.slotStates` is keyed by slot ID. The "former slots" response property went
  (`a0327ccd8`). `PublisherGameViewModel` still has `slotNumber`.
- `ReconcileOldAndNewSlots` and `SpecialGameSlotViewModel` are gone from Web and Lib.
- `IntegrationTestSupport` and the integration tests moved to the slot lists in `fb4cd9754`, with the ID tests above.
- `EditLeagueYear` in the repo compacts every publisher after saving the slots (2026-12-20). Removing a league's last
  special slot closes the gaps left while it had one; `SlotSettingsEditTests` covers it, and fails without the line.
- `ResetDraft` needed no compaction. Draft picks and pickups both take the lowest open slot, nothing is picked up
  while a draft is active, and removals already compact, so a reset draft's games are always each publisher's last.
  `MultiDraftResetTests` pins that: resetting a later draft after a pickup leaves no gap. Compacting there anyway
  would only reorder games by acquisition time.

## Step 2: Client read side

Everything that reads slots, but not the settings editor:

- A shared helper that counts standard and counter-pick slots from a slot list, used by `bidGameForm`,
  `currentBidsForm`, `minimalPlayerGameTable`, `leagueOptionsModal` and `draftScheduleModal`.
- The game tables, `slotTypeBadge`, `publisherCoverViewSlot` and `leagueGameSearch` read the slot from
  `PublisherSlotViewModel.leagueSlot`. Rosters are ordered standard slots by number, then counter picks by number, then
  former games; keys are slot IDs.
- `publisherStore`'s move mode keys `desiredPositions` by slot ID.

Done when every type-check error left is in the settings pages and components that Step 4 replaces.

Done: the game tables read `PublisherSlotViewModel.leagueSlot`, and move mode keys `desiredPositions` by slot ID. Counts
come from the two lists' lengths, so no shared counting helper was needed.

## Step 3: A table that can render outside the League page

`minimalPlayerGameTable` and `minimalPlayerGameSlotRow` read the league store (`requiredLeagueYear`,
`requiredSupportedYear`, `showProjections`, `draftOrderView`) and link to the publisher's page. To show a model
publisher on a page with no league yet, they take what they need as props (or one context object) instead, and the
League page passes its store values. A flag turns off what makes no sense for a model publisher: the Details link,
Share and the drop counts.

This step changes no behaviour on the League page, so the screenshot compare should show no difference there.

Done in `28e255623` and `4d7d0ecc0`: the tables take a `GameTableLeagueYear` instead of reading the league store. The
model publisher's flag came later, as `modelLines` (stepper plan, Step 6), which also gives each slot a placeholder line.

## Step 4: Slot editor and model publisher

Revised 2026-12-16: [the stepper plan](create-league-stepper-plan.md) rebuilds Create League and Create Conference as
steps, splits `leagueYearSettings`, and puts the model publisher beside the Roster step, with an interim count-based
roster control. That answers the layout question below and the presets, validation and model publisher items. What is
left here is the slot editor itself, which replaces the interim control.

Steve decides how the editor looks and behaves, then it's built. Questions for that conversation:

- Layout: the model publisher beside the settings on wide screens (the sidebar layout from `92be9f93e` may fit) and
  where on phones.
- How a row is added, removed, retagged and moved. Whether the default is "add a regular slot" with specials added at
  the end.
- How the editor shows, on the edit page, that removing a row will move games for some publishers.
- How much of the rest of the create and edit pages changes in the same pass, or whether that's its own plan.

Then:

- A slot editor component replaces the count inputs and `specialGameSlotSelector` in `leagueYearSettings`. It edits a
  `LeagueSlotRequest` list, filled from the response's `LeagueSlotViewModel`s, so IDs carry through with no matching.
- `leagueCreationPresets.ts` builds slot lists instead of counts plus special slots.
- `leagueSettingsValidation.ts` and the field rules check slot counts.
- The model publisher, built on the client from the slot list and the other options, on Create League, Create
  Conference and Edit League.
- This answers the open question in [the Vue 3 final review](vue3-final-review.md): with no count to change, a new
  year's special slots are never recomputed.

Done when the type-check, lint and Vitest pass, and the pages work in the browser.

Done: the slot editor is a table like a publisher's (`leagueSlotEditor`, with `leagueSlotForm` for a slot's name and
tags), on the Roster step of the create pages and on Edit League (`d6b001c56`). It replaced the interim count control.
Presets build slot lists. `specialGameSlotSelector.vue` stays only because Manage Drafts still imports it.

## Step 5: Manage Drafts

Looked over 2026-12-22. The page is blank for a manager: a call to a function that no longer exists stops it rendering.
Its design mostly stands. The work, in order, each part its own commit:

1. **Get the page working.** Done. One draft's date, counts, draft styles and counter pick checkbox move out of
   `DraftCreationSettings` into a component that Create League, Edit League and both of this page's forms share. The
   requests send the draft styles, and Add sends `additionalSlots` from its two counts. `specialGameSlotSelector.vue`
   goes. Fixed along the way:
   - A started draft's scheduled date could be edited, and the server refused the save. It locks with the rest.
   - Nothing said when the drafts add up to more games than the roster. The create pages' warning shows. It doesn't
     block, since the server allows it until the draft starts and more slots can come later.
   - When bids stop at the next scheduled draft, a later draft needs a date, as Edit League requires.
   - The counter pick checkbox shows only for a draft after the first, where it means something.
   - A finished year offered Edit, Delete and Add, which the server refuses.
2. **Add Draft's slots.** Deferred 2026-12-22 to the plan for new slot requirements, which should settle what choosing a
   new draft's slots looks like. Settled 2026-12-30: adding a draft no longer adds slots, since they could be filled by
   bids before the draft. The manager adds the draft first, then its slots on Edit League, tied to it. The two counts
   and `additionalSlots` are gone.
3. **The One Shot warning**, below. Done. It also asks when an edit leaves the only draft smaller or larger than the
   roster, which ends One Shot too.
4. **The drop reminders**, below. Done 2026-12-23, not as first planned:
   - A draft can start with as many games as any one player has open slots, even past what the drafts were planned to
     fill. Before, a full league's later draft couldn't be raised to replace drops. Anything that fits the plan still
     starts, whatever was picked up in between. Edit League and Manage Drafts judge "too many games" the same way.
   - **Unfilled slots.** An alert at the top of the page has a table with a row each for standard games and counter
     picks: roster slots, drafted so far, to be drafted, and the gap. When drops change the gap, another column has
     the gap for the player with the most open slots. Below it is how many more games the drafts need. It shows with
     bids off whenever someone will be left short, including before the first draft and after the last, but not during
     a draft or once the year is finished.
   - **Skipped rounds.** A draft with more games than a player has open slots skips that player's later rounds. The
     card of a draft that hasn't started names those players, for standard games and counter picks separately, taking
     the drafts before it to fill their slots first. It shows with bids on too, and when nobody is left short, as after
     raising a draft to replace one player's drops. The table has the same message on an (i).
   - Publishers without users count for neither, since the draft always skips them.
   - Nothing shows on the League page: a gap never stops a draft from starting, so it doesn't belong with the draft
     readiness messages.
   - The new draft form opens from a button, and has a Cancel.

Also, from the stepper work: the draft order modes, the counter pick checkbox that means nothing on the first draft, and
deleting `specialGameSlotSelector.vue`. All in part 1.

From [the Edit League plan](edit-league-plan.md)'s Step 4: adding a draft to a One Shot league asks first, with the same
warning as Edit League, since the league stops being One Shot.

Added 2026-12-20: a multi-draft league with drops but no bids replaces dropped games only if the manager raises a
later draft's games to draft (players with full rosters are skipped in the extra rounds). The manager learns this at
creation but has to act months later, so two reminders go where it matters (as first planned; part 4 above is what was
built):

- **Manage Drafts.** Beside each upcoming draft, what the rosters need: the most open standard slots any player has,
  against the games left to draft in this draft and the ones after it. A warning when someone has more open slots
  than the remaining drafts will fill, and possibly a button that raises this draft's games to draft to cover it.
- **League page.** Before a later draft, if someone's open slots exceed what the remaining drafts will fill, a
  non-blocking line for the manager in the draft status area, linking to Manage Drafts. Players don't see it.

Both work from the rosters' open slot counts, which the League page already has. Their words are Steve's.

## Step 6: Tests and screenshots

- UI tests: the settings and draft tests locate the editor by role and label; add tests for adding, removing, moving
  and retagging slots, a special slot mid-roster, and an edit that moves games.
- Integration tests, unit tests and Vitest, all passing.
- Screenshot compare against main. The League and Publisher pages should look the same except where a special slot is
  now mid-roster; the settings pages are expected to change.

## What came after

Built on `slot-editor` between 2026-12-24 and 2027-01-01, once the steps above were done:

- **New slot options** (`2026-12-24_000_newslotrequirements.sql`): banned tags, tags on counter pick slots, slots that wait for a
  later draft, opening and closing dates, release date windows, custom scoring, and a color and description. The server checks
  them for draft picks, claims, bids, drops, trades and moves.
- **Presets** on the create and renew pages, for variety, for dates, and for which draft each slot belongs to.
- **Draft ties by number.** Requests name a slot's draft by its number, and Manage Drafts won't remove a draft with slots tied to it.
- **Draft start checks.** The create and renew pages won't make a league whose draft couldn't start; Edit League and Manage Drafts
  warn.

Left as a known issue: [a league can't require a slot to be filled in the first
draft](known-issues/slots-not-guaranteed-filled-in-first-draft.md).

## Deploying

A tab opened before the release sends the old settings shape and gets a 400 until it's refreshed. Ship at a quiet time.
