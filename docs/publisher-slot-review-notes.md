# Publisher slots: review notes

Findings from reviewing [Step 2 of the publisher slot plan](publisher-slot-plan.md), the domain layer, as a checklist
to cross off. Written 2026-10-13 against `7b582c7d2` on `new-slot-system`; line numbers are as of that commit and will
drift, so search for the named code if a line has moved.

When an item is done, tick it and add the commit. When one is dropped, tick it and say why.

## Bugs

- [x] **B1. Tag-only slot edits are silently dropped.** `LeagueSlot` equality is by ID only, so
  `LeagueOptions.GetDifferences` (`LeagueSlots.SequenceEqual`, `LeagueOptions.cs:242`) sees no change when a slot's
  tags or name change. If that is the only edit, `HasChanges` is false and `EditLeague` never calls
  `EditLeagueYear`. Keep ID equality (dictionary keys rely on it) and compare a value projection in the diff, e.g.
  counter pick, number, name and tags.
  - Fixed in `f8a2656b5`: `LeagueSlotDifferenceFunctions.GetSlotDifferences` matches slots by ID and compares tags (as a set), name
    and number, one log line per change ("Slot 3 required tags changed from 'New Game' to 'New Game' or 'Remake'.",
    "Slot 2 removed.", "Slot 3 moved to slot 2."). That replaces the before/after dump of every slot. Renumbering
    caused by an add or remove isn't reported as a move; a kept slot whose number changed says "(was slot N)".
    Numbers are 1-based. Tests in `LeagueSlotDifferenceFunctionsTests`, run in a scratch project against Lib since
    the Test project doesn't build until Step 4.
- [x] **B2. New counter-pick slots are created as standard slots.** `LeagueOptions.WithNewDraftOptions`
  (`LeagueOptions.cs:284`) passes `false` for the counter-pick flag when numbering new counter-pick slots.
- [x] **B3. Former games carry a made-up slot ID.** `tbl_league_formerpublishergame` has no slot column, but
  `FormerPublisherGame` wraps a `PublisherGame`, whose `LeagueSlotID` is non-null, so `FormerPublisherGameEntity.ToDomain`
  (`FantasyCritic.MySQL/Entities/FormerPublisherGameEntity.cs:72`) has to invent one; it passed `0` before. The
  interface is covered (`OptionalLeagueSlotID => null`), and the `LeagueYear` slot check looks only at current games,
  but anything reading `former.PublisherGame.LeagueSlotID` gets the made-up value. Options: give
  `FormerPublisherGame` its own fields, or accept `Guid.Empty` and document it.
  - Fixed in Lib: `FormerPublisherGame` no longer wraps a `PublisherGame`. It has its own fields (everything but the
    slot) and `PublisherGame.GetFormerPublisherGame` copies them across. Left for Step 4, outside Lib:
    - `FormerPublisherGameEntity`: the constructor and `ToDomain` read and build through `.PublisherGame`. The
      constructor also never sets `AcquiredInTradeID`, so the insert always writes null for it; worth fixing then.
    - `DomainConversionUtilities.GetActivePickupBids` and `GetConditionalDropPublisherGame` (both copies, the other in
      `MySQLFantasyCriticRepo`) key their lookups by `.PublisherGame`. When a bid's conditional-drop game is a former
      game, they hand back `former.PublisherGame` as the bid's `PublisherGame`, so that case now has to build a
      `PublisherGame` itself and needs a slot ID, like the fake game just below it. `CanConditionallyDropGame` fails
      such a bid before the slot is read, so `Guid.Empty` would do, but it is the same made-up value in a new place.
    - `PublisherGameViewModel(FormerPublisherGame, ...)` reads everything through `.PublisherGame`, including
      `WillRelease`/`CouldRelease`, which live on `PublisherGame` and have no former-game equivalent yet.

## Design questions

- [x] **D1. How a settings edit matches slot IDs.** `LeagueYearParameters` takes `LeagueSlot`s with IDs, so whatever
  builds them from the Web request ("counts + special slots") decides which rows survive. The plan says match by
  (counter pick, slot number). Combined with "special slots go last", that moves tags between rows. Example: 10 slots
  with specials at 8 and 9, shrunk to 9 keeping both specials. Row 7 gains special 0's tags, row 8 gets special 1's,
  row 9 is deleted and its game displaced. The old algorithm kept games in their special position.
  - Proposed: match regular slots in order to existing regular rows, and special position k to the k-th existing
    special row, renumbering rows as needed. Games keep their tags; only the extra rows are deleted. Renumbering hits
    the same transient unique-key problem as reorder, so the repo needs that trick in one more place.
  - Proposed: this matching lives in Lib, since it is the "keep IDs" rule; Web only translates request shapes.
  - Shapes D3 and the Step 4 settings-edit repo work, so settle it first.
  - Implemented in Web (`EditLeagueYearRequest.ReconcileOldAndNewSlots`), since it only exists to bridge the
    count-plus-special-slots request and goes away when the front end sends slots. Per kind, each requested slot
    first takes the lowest unclaimed existing row with the same tag set (regular slots match regular rows, specials
    match specials with their tags), then leftover requested slots take leftover rows in slot order and are retagged.
    Rows left over after that are deleted. Every kept row takes the requested slot number, so specials end up last.
    Checked in a scratch project: no change keeps every ID and number; removing either special at the same size, or
    turning a regular slot into a special, deletes nothing; the 10-to-9 example above deletes only regular row 7;
    a D3 layout (special in the middle) round-trips with the special renumbered to last and its ID kept.
  - Superseded by [the slot editor plan](publisher-slot-editor-plan.md): the client sends the slot list with its IDs,
    so there is nothing to match, and `ReconcileOldAndNewSlots` is deleted.
- [x] **D2. The placement rule on contraction.** Settled in `13e78ea92`/`4fb37155c`: eligible under the new options,
  then regular before tag-restricted, then lowest number, then any open slot. Recorded in the plan (Steps 2 and 5).
- [x] **D3. Special slots are no longer always last.** `WithNewDraftOptions` appends new regular slots after the
  existing specials. Fine for the domain, but the Web layer's `SpecialSlotPosition` and `OverallSlotNumber` assume
  specials are last. Under D1 as proposed, the next settings round trip renumbers the rows and games follow their IDs;
  under number matching it would retag them.
  - Decided 2026-10-25: **special slots stay last in this phase.** The client copes with a special slot anywhere
    (rosters sort by `OverallSlotNumber`, reorder is keyed by slot number), but the settings request is "count plus
    special slots" and can't say where a special sits, so `ToDomain` numbers specials last. Left mid-roster after a
    new draft, the special would jump to the end on the manager's next settings save, even one that changed nothing,
    and the save would log slot moves.
  - `WithNewDraftOptions` numbers new regular slots straight after the existing regular slots, shifts the existing
    specials up past them, and puts new specials after those. Games reference slot IDs, so no game moves; only slot
    rows are renumbered. `CreateLeagueDraft` in the repo saves the full slot list through the same reconcile as
    `EditLeagueYear` (park numbers, insert new rows, update kept rows), rather than only inserting the new rows.
  - This is a phase 1 rule. The phase 2 slot editor lets managers place slots themselves, and removes it along with
    the count-plus-special-slots request shape.
- [x] **D5. Copying options to a new league year reused slot IDs.** `LeagueOptions` carries slot identity, but four
  paths copied one league year's options, IDs included, into another, and failed on `tbl_league_slot`'s primary key:
  league renewal (`UpdateOptionsForYear` passed `LeagueSlots` through), adding a league to a conference, renewing a
  conference league, and starting a new conference year. Only the conference clone had tests (found 2026-10-25,
  `ConferenceCloneTests`).
  - Decided 2026-10-25: a slot ID means something only inside its league year, and a new league year has nothing to
    keep, so every copy gets fresh IDs. `LeagueOptions.CopyForNewLeagueYear(year)` replaces `UpdateOptionsForYear`:
    each slot gets a new ID and keeps its number, name and tags, and the scoring system falls back to that year's
    default when unsupported. All four paths use it, so the two conference renewal paths now get the scoring
    fallback too, which they lacked on `main`. A path that forgets it still fails loudly on the primary key.
  - Rejected: the repo minting IDs on insert (it would silently rewrite domain IDs, and ID creation would be split
    between Lib and MySQL), and a separate slot-definition type without IDs (cleaner, but a refactor better done with
    the phase 2 slot editor).
  - Done as decided, and merged with the rest in `d812a6495`.
- [x] **D4. Two sources of truth in `LeagueYearParameters`.** It still has `StandardGames` and `CounterPicks`, which
  `LeagueOptions(LeagueYearParameters)` ignores. Drop them, or validate that they match the slots.

## Smaller items

- [x] **S1. `Validate` gaps** (`LeagueOptions.cs:94`). It doesn't reject tags on counter-pick slots. The migration
  guarantees none exist, but `HasSpecialSlots` and `GetClaimErrorsForLeagueYear` would count them. It also doesn't
  check that slot numbers run 0..n-1, which `WithNewDraftOptions` assumes when it numbers new slots from `Count`.
  - Counter-pick tags rejected in `87d8467c4`. Slot numbers are checked alongside it: standard and counter-pick
    slots must each run 0..n-1.
- [x] **S2.** `Publisher.GetCounterPickedGameIsValid` (`Publisher.cs:198`) uses `LeagueSlots.Single(...)` where
  `LeagueSlotDictionary` would do.
  - Fixed in `87d8467c4`.
- [x] **S3.** `ReorderPublisherGames` takes a mutable `Dictionary<LeagueSlot, PublisherGame?>` in
  `IFantasyCriticRepo.cs:60` and `PublisherService.cs:208`. The convention is `IReadOnlyDictionary`.
  - Fixed in `87d8467c4`.
- [x] **S4.** The "not acquiring now" fallback in `SlotEligibilityFunctions.GetPublisherSlotAcquisitionResult`
  (`SlotEligibilityFunctions.cs:57` and `:76`) returns `LeagueSlots[0]`, a standard slot even for counter-pick bids.
  It is only a placeholder, but the first slot of the matching kind would be more honest.
  - Fixed in `87d8467c4`.
- [x] **S5.** `SlotEligibilityFunctions.GetTradeSlotResult` (`SlotEligibilityFunctions.cs:117`) no longer uses its
  `publisher` or `leagueYear` parameters.
  - Fixed in `87d8467c4`.
- [x] **S6.** `LeagueSlot.FakeSlot` (`Guid.Empty`, `LeagueSlot.cs:6`) exists only for `RoyaleService.cs:191`. A
  `ClaimResult` that can succeed without a slot would be cleaner.
  - Fixed: `FakeSlot` is gone and Royale returns `ClaimResult.SuccessWithoutSlot()`. The public constructors still
    need a slot to succeed, so a league claim can't succeed without one by accident.
- [x] **S7.** `LeagueSlot.cs` sits at the Lib root, namespace `FantasyCritic.Lib`, rather than in `Domain/` with the
  other domain types.
  - Fixed in `87d8467c4`.
- [x] **S8.** `LeagueSlot.ToString` (`LeagueSlot.cs:44`) leaves a trailing `|` when the slot has no name. That string
  appeared in the settings-change log; since B1 the log no longer uses it, so this is cosmetic only.
  - The trailing `|` is gone in `87d8467c4`, but the counter-pick prefix became its own part, so a standard slot
    now prints `|0|REG` and a counter pick `CPK-|0|REG`. Fixed after that: back to `0|REG` and `CPK-0|REG`.
- [x] **S9.** `LeagueOptions.StandardGames`, `CounterPicks` (`:67`-`68`) and `SpecialGameSlots` (`:89`) are
  recalculated on every call, including inside per-publisher loops. `LeagueOptions` is immutable, so compute them
  once in the constructor.
  - `StandardGames` and `CounterPicks` done in `87d8467c4`, `SpecialGameSlots` after it.
- [x] **S10.** The `MakeSlotsConsistent` job (job type, handler, registry entry) and
  `IFantasyCriticRepo.ManualMakePublisherGameSlotsConsistent` are still in Lib. The plan deletes them with
  `OrganizeSlots`; check whether existing job rows of that type need handling. (Found while updating the plan.)
  - Checked 2026-12-09: the premise has changed. Compaction wasn't deleted: `MakePublisherGameSlotsConsistent` still
    runs `SlotCompactionFunctions` after a game is removed, and the job runs it over a whole year. Job rows exist: 16
    locally (from `GetJobsTests`) and 2 in the production snapshot (manual runs on 2026-10-03 and 10-06), and
    `tbl_job.JobType` has a foreign key to `tbl_job_type`, so removing the type also means deciding what happens to
    them.
  - Dropped (Steve, 2026-12-09): the job stays, runnable, because compaction is still live. Its history must never be
    deleted. The automatic compaction is what keeps leagues without special slots gap-free (the snapshot of
    2026-12-06 has no gaps among 9,780 such publishers for 2026), not the job, which last ran in production on
    2026-10-06. Retiring it later would need a retired job type: `JobEntity` reads types with `FromValue`, which throws
    on an unknown one, and the registry wants a handler for every type.
- [x] **S11. `Publisher.GetPublisherSlots` silently skipped a game whose slot isn't in the options.** Fixed in
  `7b582c7d2`: the `LeagueYear` constructor now throws on such a game.
