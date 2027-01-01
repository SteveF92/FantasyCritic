# Create League as a stepper

**Status: done** (2027-01-01). Merged into main in `ffed7c8d1`.

## Context

[The slot editor plan](publisher-slot-editor-plan.md) moves the Web API and the client to slot lists. Its Step 4, the
slot editor and model publisher, was waiting on design questions about the create and edit pages. This plan answers the
page-level ones by rebuilding Create League (and Create Conference) as a series of steps. The slot editor itself still
needs its own design pass; this plan builds the structure around it and leaves a simple roster control in its place.

Today Create League is two stages in one long page: a preset form with a Select Preset button, then the whole of
`leagueYearSettings` below it, then Other Options and the Create League button. `leagueYearSettings` is shared with
Create Conference and Edit League.

The steps are purely client side. It is still one request, sent at the end.

## Decisions

Agreed with Steve on 2026-12-16.

### The steps

| # | Step | Contents |
|---|---|---|
| 1 | Basics | League name, the intended number of players, game mode, experience level. The year is shown, not chosen. |
| 2 | Roster Settings | Number of games, number of counter picks, eligible tags, special slots (later the slot editor). The model publisher shows beside them. (Built: the slot editor; the model publisher went to the last step.) |
| 3 | Draft Settings | Today's draft settings, plus the draft order modes, which no page shows yet. |
| 4 | In-Season | Bids, drops and trades, one step. |
| 5 | Advanced Settings | Today's Advanced Settings, as a step rather than a collapse. |
| 6 | Other Options, review and create | Public, custom rules and test league, a review of the settings, and the Create League button. (Built as Review + Create, with the model publisher.) |

- **No year selector.** The page takes the highest open year, as it already does by default. In practice only one year
  is open for creation at a time. The year is still shown somewhere in the process.
- **Draft order modes:** the page recommends Linear for counter picks only when the number of counter picks to draft is
  even and above zero. `getDefaultCounterPickDraftOrderMode` already defaults that way (it also picks Linear for zero,
  which is harmless as a default but shouldn't show a recommendation). Standard games default to Snake.
- **Steps that don't apply** to the game mode (In-Season for One Shot) keep their place in the header, faded and
  disabled, rather than disappearing.
- **The step is in the URL, and the form survives a refresh.** Revised 2026-12-20: the decision on 2026-12-16 was no
  steps in the URL, since a refresh lost the form anyway. With six full steps, losing the form to a refresh or a stray
  Back hurts too much, so Step 7 puts the step in the URL and saves the form in progress.

### Moving between steps

- Back is always allowed. Basics can be revisited freely.
- Next on Basics applies the preset, as Select Preset does today. If the manager has already been past Basics once and
  has changed a preset answer (players, game mode or experience level) since the preset was applied, Next warns that
  the later steps will be replaced, and only replaces them on confirmation. Changing only the league name never warns,
  and Next with unchanged preset answers just moves on.
- A header entry is clickable for a step that has been visited, isn't disabled, and has every step before it valid. So
  a manager who goes back and breaks something can't jump past it.

### Validation is per step

- Each step checks only its own fields, and Next is blocked until it passes. Problems show on the step that has them.
- There is no whole-form client check. The server is still the final check; its error shows on the last step.
- Each create step gets its own vee-validate form scope (the `<ValidationForm>` component, which provides a form to its
  slot), rather than one page-level `useValidationForm`. Edit League, which stays one page, keeps one form.
- `leagueSettingsProblems` splits into one problem function per step (roster, draft, in-season). Edit League shows all
  of them together.
- Following from this, "only allow bids for games that release before the next scheduled draft" moves onto the Draft
  step for Multi Draft leagues on the create pages, since it decides whether the later draft dates are required. On
  Edit League it stays with bids, since a multi-draft league edits its drafts on Manage Drafts.
- "Games to draft can't exceed the roster" is a Draft step problem. If the manager lowers the roster afterwards, the
  Draft step becomes invalid and the header won't let them jump past it.

### The slot editor waits

The slot editor needs its own design work. Until then the Roster step uses an interim control on the slot lists: the
two count inputs and today's special slot selector. A count change adds unrestricted slots at the end or removes them
from the end; existing slots keep their IDs, which matters on Edit League. The slot editor later replaces this control
and nothing else.

It has since come: the slot editor replaced the interim control in `d6b001c56`.

### Splitting leagueYearSettings

It becomes section components, one per step's worth of settings: Roster, Draft, In-Season and Advanced. Each takes the
settings request (or the part it edits) as its model and emits changes; the `computeModelValue` helper moves where they
can all use it. The create pages put the sections in the stepper. Edit League stacks the same sections on one page, in
step order, so eligible tags and special slots move up beside the roster counts there too.

The stepper is a generic component in `components/generic/`: a header of steps, Back and Next, and one body per step,
kept mounted with `v-show` so a step's fields keep their values and validation state while hidden. On phones the header
needs a compact form, such as the current step's number and name, since six labelled steps won't fit across.

## Workflow

- Branch: `slot-editor`, with the rest of the slot work.
- Commit this plan first, and again whenever it's revised.
- One step at a time: build, test, commit, then stop for review.
- New words the site shows use the `STEVEWRITES` marker, listed in the reply (see CLAUDE.md). The step names above are
  Steve's. Back, Next, the preset warning, the shown year, the last step's name, the model publisher's placeholder name
  and any new hint text are markers until Steve writes them.

## Status

| Step | State |
|---|---|
| 1 The scheduledDate report | Done: the cause is on main's Edit League path, already fixed on this branch in `d1a43bbf1`. |
| 2 Interim roster control | Done, and since replaced by the slot editor (`d6b001c56`). Manage Drafts still fails the type-check; it's Step 5 of the slot editor plan. |
| 3 Section components and per-step problems | Done, checked in the browser. The screenshot compare is blocked: `IntegrationTestSupport` doesn't build yet. |
| 4 The stepper component | Done (`formStepper`, rules in `utilities/stepper.ts`), its look settled on Create League. |
| 5 Create League on the stepper | Done: plumbing, the layout pass step by step, then a Multi Draft and a One Shot pass. A league of each game mode was created in the browser and checked in the database. |
| 6 The model publisher | Done, on Review + Create rather than beside Roster (`ff07ae0cb`), with drafted and pickup lines. |
| 7 The step in the URL and saved progress | Done, checked in the browser. |
| 8 Create Conference on the stepper | Done: both pages on `leagueCreationStepper`, checked in the browser. |
| 9 Tests and screenshots | Done for both create pages: their UI tests walk the steps and the screenshots take each step. The Edit League date test is in, with [Edit League's own plan](edit-league-plan.md). |

### What's left, in order

Agreed with Steve on 2026-12-20, across this plan, [the slot editor plan](publisher-slot-editor-plan.md) and work
neither plan covers yet:

1. **Tests first.** The test projects build and pass again, so everything after can run the UI suite and the screenshot
   compare. In three commits, each stopping for review:
   1. `IntegrationTestSupport`, the integration tests and the UI tests build on the slot lists, and the integration
      and unit tests pass (slot editor plan, Step 6's first part). Done in `fb4cd9754`.
   2. The two compactions, with their integration tests (slot editor plan, Step 1's remainder). Done: the settings edit compacts; a reset turned out not to need it.
   3. The UI tests walk Create League's steps, the new tests Step 9 lists for it, and the screenshot list takes a shot
      per step. The UI suite and the screenshot compare pass. Done, apart from eight failures the tests can't fix: Manage Drafts throws
      until slot editor plan Step 5 (four tests), and the Discord Bot page's button fails colour contrast, on main too
      (four).
2. **Create Conference on the stepper** (Step 8), pulling out what the two create pages share. Its UI tests come with
   it. Done.
3. **Start New Year, for a league and a conference** (its own plan and chat). The year is added only once its settings
   are chosen, on a variant of the create page, rather than copied and then edited. Every draft carries over: today a
   league's new year keeps only its first draft, and a conference's clears its drafts' dates. Plan:
   [start-new-year-plan.md](start-new-year-plan.md). Done.
4. **The "already have a league" alert** on Create League, pointing a manager who probably meant to start a new year
   there. The classic case is someone with no league older than one year. Done: at the top of Basics, dismissible, a link
   to Renew League for each league its manager can renew that has last year and not the new one (`leaguesToRenew.ts`).
   It leaves out archived and test leagues and a conference's. Create Conference doesn't get one: conference managers are
   very unlikely to make the mistake.
5. **Edit League and Manage Drafts** (its own chat): Edit League for mid-year edits only, the Vue 3 final review's
   items on it, and slot editor plan Step 5. Plan for Edit League: [edit-league-plan.md](edit-league-plan.md). Done.
6. **A full run** of every suite, and the screenshot compare against main. Done 2026-12-22. Everything passed but the
   Discord Bot page's four contrast failures, which main has too. Six of the compare's 54 captures couldn't be made
   on main's side, whose client can't read the new slot data; this branch's client had no errors. Manage Drafts'
   unfilled slots and skipped rounds came after it, with the client tests and the league settings UI tests run again.
7. Then, in a later chat, new requirement options for special slots, and choosing a new draft's slots on Manage Drafts, closing out the slot plans.
   Done 2027-01-01: see [What came after](publisher-slot-editor-plan.md#what-came-after) in the slot editor plan. A new draft's slots
   are added on Edit League, not Manage Drafts.

---

## Step 1: The scheduledDate report

A draft's scheduled date was reported as not persisting. Reproduce it before changing anything, on the seeded database:
create a Standard and a Multi Draft league with dates, then edit a Standard league's date on Edit League, and check the
League page, Manage Drafts and `tbl_league_draft`. Do it on main as well as this branch, to know whether production has
it.

What's known so far: the server writes `ScheduledDate` on every insert and update path, and `LeagueDraftEntity` reads it
back. On the create pages One Shot leagues never show a date, and the One Shot sync rebuilds the draft without passing
the existing one to `buildOneShotDraft`, so it would drop a date if one could be set. Step 5 gives One Shot a date, so
that sync has to keep it.

Done when the cause is found and fixed, or the report is shown not to reproduce. A fix goes in its own commit.

Found 2026-12-16, by reading the code rather than reproducing it: the report came from Edit League. On main, the
repo's `EditLeagueYear` updates the first draft with `editFirstDraftSQL`, which has set only `GamesToDraft`,
`CounterPicksToDraft` and `CounterPicksMustBeFromThisDraft` since the multi-draft work (`fe9c9def1`, 2026-05-24). The
service puts the new date on the domain draft, and the settings-change action even records "Draft scheduled for ...",
but the date never reaches `tbl_league_draft`. Every other path (create league, create conference, Manage Drafts' add
and edit, new year) writes it. Steve's `d1a43bbf1` (2026-12-13) adds `ScheduledDate` to that update on this branch, so
production keeps the bug until `slot-editor` merges, unless main gets the one-line fix on its own.

It couldn't be reproduced in the browser: main can't run against the shared Docker database, whose `tbl_league_draft`
now has this branch's order-mode columns with no default, and this branch's Edit League doesn't save yet (it builds the
first draft without the order modes). The test for "editing a single-draft league's date keeps it" is
`LeagueSettingsTests.ASingleDraftsScheduledDateIsKept`, through the page.

## Step 2: Interim roster control

- A roster component that edits the two slot lists through the count inputs and today's special slot selector, as in
  the decisions. It replaces the count inputs and `specialGameSlotSelector` usage in `leagueYearSettings`.
- `leagueCreationPresets.ts` builds slot lists, and changing the count on fresh settings no longer recomputes the
  special slots (the open question in [the Vue 3 final review](vue3-final-review.md)).
- `leagueSettingsValidation.ts` counts slots.

Done when the settings pages type-check, the three pages work in the browser, and Edit League keeps slot IDs on a save
that changes nothing.

How it came out (2026-12-16):

- `useRosterSlots` holds the standard slots as rows that know whether they're special, so a special slot with no tags
  chosen yet stays on screen. The rules are plain functions in `utilities/leagueSlots.ts`, with Vitest coverage.
- New regular slots go after the last regular slot; a lower count removes the last regular slots, then the last special
  ones. Add Special Slot turns the last regular slot into a special one and moves it to the end, so the number of games
  doesn't change, as before; it's disabled when every slot is special. Remove turns the special slot back into a regular
  one, after the last regular slot.
- The count inputs apply on change (blur, Enter or the spinner), not on every keystroke: typing "10" passed through
  "1", which removed special slots.
- Edit League builds its request from the response field by field, copying each slot's ID. Checked on the seeded
  database: a save with no change, then one more game and a draft date, kept every existing slot ID, put the new slot
  after the last regular one, and saved the date.

## Step 3: Section components and per-step problems

- Split `leagueYearSettings` into the Roster, Draft, In-Season and Advanced sections. Edit League stacks them.
- Split `leagueSettingsProblems` into per-step functions, with Vitest coverage.
- Create League and Create Conference still show one long page at the end of this step, now made of sections.

The screenshot compare should show Edit League's sections reordered and no other change.

How it came out (2026-12-16):

- `leagueRosterSettings` (the counts, Eligibility Settings, Special Game Slots), `leagueInSeasonSettings` (Bidding,
  Game Dropping, Trade, in that order) and `leagueAdvancedSettings`. `leagueYearSettings` is gone. The markup moved as
  it was.
- In-Season hides itself for One Shot with `v-show`, as its sections did, so it stays mounted and its game mode watcher
  still turns bids off.
- The Draft section is not a component: each page puts its own content under the Draft Settings heading. On Edit
  League that is the first draft's settings, or for a multi-draft league the pointer to Manage Drafts, which now sits
  under the heading too.
- `modelValueFields` in `utilities/` makes the computed field properties for all three sections and the presets form.
- Every check `leagueSettingsProblems` made is about the drafts, so it is now `draftSettingsProblems`. The roster and
  in-season settings have only their field rules for now.
- Not run: the screenshot compare. The UI tests reference `IntegrationTestSupport`, which still uses
  `SpecialGameSlotViewModel` and the count fields (slot editor plan, Step 1), so they don't build.

## Step 4: The stepper component

A generic stepper in `components/generic/`, as in the decisions: header with done, current, upcoming and disabled
states; Back and Next; bodies kept mounted; a compact header on phones. The header is a list of buttons with
`aria-current="step"` on the current one. It knows nothing about leagues: the page tells it each step's title, whether
it's disabled and whether it's valid, and handles Next.

Built against a small Vitest test, then looked at together on Create League in Step 5 before the rest of that step.

## Step 5: Create League on the stepper

- Basics: name and the preset questions; the year shown; Next applies the preset, with the warning in the decisions.
- Roster Settings: the roster control and eligible tags.
- Draft Settings: the drafts, the order modes with the Linear recommendation, the bids-before-next-draft checkbox for
  Multi Draft. One Shot shows its single draft's date and order modes, with games and counter picks to draft following
  the roster.
- In-Season, disabled for One Shot.
- Advanced Settings.
- Other Options, a review of the settings, the server error if there is one, and Create League.

Done when the type-check, lint and Vitest pass, and every game mode creates a league in the browser.

Plumbing, done 2026-12-16:

- The preset is applied the first time Basics is left, and again only when its answers have changed and the manager
  confirms. While they differ from the applied ones, Basics counts as invalid, so the header can't leave it either.
- Each step is a `validationGroup` (a vee-validate form of its own). Next Step validates the step and shows its field
  errors; the Draft step also needs the draft problems clear. Create League needs every step that applies to be valid.
- One Shot has a Draft step: the date and the order modes, with games and counter picks to draft following the roster.
  The One Shot sync keeps the date and the order modes.
- The draft settings show both order modes, the counter pick one only when counter picks are drafted, with a hint when
  an even number of counter picks is drafted in Snake order. Edit League shows them too.
- For Multi Draft, the bids-before-next-draft checkbox is on the Draft step, shown whether or not bids are on yet;
  In-Season leaves it out on the create page.
- Advanced Settings doesn't collapse on the create page; Edit League keeps the collapse.
- The server's error shows on Review + Create, above the button.

Left for Steve's layout pass: the order mode labels and hint, the preset warning, where the year shows, the dropped
preset copy ("These settings are just to provide a baseline..." and "The following settings are our recommendation
for..."), what Review + Create reviews, and the "Can't create league" alerts there.

Added after the layout pass (2026-12-20):

- Basics asks a Multi Draft league how many drafts to hold (2 to 10), a preset answer like the others.
- A Multi Draft preset drafts the whole roster, since its bids start off: half the games and half the counter picks
  (rounded down) in the first draft, the rest spread evenly, and every draft with a game. Any games left over go one
  each to the first drafts, starting with the very first (changed 2026-12-30; before, and still for counter picks, they
  went to the earliest of the later drafts). The number of drafts also raises the recommended number of games, so that
  every draft after the first has at least 4, and the first at least 4, 6 or 10 for Beginner, Standard or Advanced. A
  first draft gets less than half of the roster when the others would be short of 4.
- With the slots divided across drafts, the Expansion Pack slot is in the first draft and the Flex remake in the
  second. A third of each draft's other slots, rounded down, are New Gaming Franchise slots, so it has at least twice as
  many regular ones (2026-12-30). A league with one draft keeps its number of them.
- The Roster step says nothing about drafts, and lists the slots by kind: regular, New Gaming Franchise, Expansion Pack,
  Flex remake. Ones with release dates are the last of the regular ones. Each draft's section on the Draft step lists its
  slots, always from the least to the most special, with a button for every draft (and P for pickups while bids
  are on) that sends the slot there (2026-12-31). While a league's slots are all alike, the drafts keep their number fields
  and nothing is tied, which is why Beginner leagues have no slot editor.
- The Presets box has a checkbox for a variety of games, and a choice of one kind of timed slots (2026-12-31). Each kind
  gives dates to at most three regular slots, going by today's date, so that a league has months to hold its draft:
  - Spread out releases: a slot for each quarter that hasn't started, except Q1, that needs a release in it. With several
    drafts, the Q4 slot is in the last draft and the others are in the first.
  - Picks at various times: a slot that opens with each of those quarters and never closes. Classic only.
  - Called shots: two slots that need a Q4 release, to fill by the end of the quarter the league is created in, or of the
    next one in a quarter's last month. Not offered from June on, when that would be too close to the releases. Classic
    only.

  A kind with no slots left to give isn't offered. Under the server's rules for starting a draft, a league made this way can
  always start its first draft for at least 31 days (called shots), 92 days (releases) or all year (picks).
- Each draft is checked by the server's own rules for starting one (`getDraftStartProblems`, 2026-12-31): enough slots that
  can be filled on its date, and none that it was the first chance to fill already missed. The first draft is checked as of
  today when it has no date, and a later one without a date isn't checked. The steps of a new league or year don't go on
  until it's solved. Edit League and Manage Drafts only warn, and count the slots that players have already filled.
- Once any slot is special, games and counter picks are both listed, and the numbers are only shown. A counter pick that
  goes with a later draft is then tied to it, like a game slot, even if the counter picks are all alike (2026-12-31).
- While the slots are listed, a box at the top of the drafts explains them, with a button that divides them as a new
  league's are: the recommended number for each draft, with its mix of kinds as far as the slots allow, and none for
  pickups (2026-12-31). The slots and their order on the Roster step stay as they are. The button only shows while the
  slots are divided some other way.
- Every draft after the first has a checkbox for keeping the first draft's styles, and shows its own only when it's
  unchecked (2026-12-31). While the first draft has the recommended style for its number of counter picks, the others have
  the one for theirs. Once the manager changes it, they have the same one. Manage Drafts still shows each draft's own.
- A slot without a name of its own is called after the kind of game it needs, numbered within the kind: Regular Game 2, New
  Gaming Franchise 1, Flex Slot 1. This goes for Edit League too.
- Multi Draft's Enable Bids moved to the Draft step, with "only allow bids before the next draft" under it, in a Bidding
  Settings section. With bids off, any game or counter pick left to pick up blocks the Draft step.
- The Draft step ends with a Game Breakdown: drafted and pickup games and counter picks, each draft's games for Multi
  Draft, and the pickup counter pick rule.
- The example publisher shows "Drafted Game N" and "Pickup Game N" lines (plain "Game N" once any slot is special) and
  "Drafted" and "Pickup Counter Pick N", with the empty-slot warning only on pickup counter picks.
- The Roster step's game count text depends on the game mode, and explanations replaced most FAQ pointers.

The Multi Draft and One Shot passes (2026-12-20):

- With bids off, In-Season's Bidding Settings leaves out the bidding system, counter pick bids and minimum bid. Create
  League points back to Enable Bids on the Draft step; Edit League and Create Conference keep only the checkbox.
- A Multi Draft league with drops but no bids gets a note on In-Season: dropped games are made up by raising a later
  draft's games to draft. The reminders for when that happens are slot editor plan Step 5.
- The Advanced section takes the game mode and leaves out, for One Shot, the four settings about bids, drops and pickup
  counter picks, on all three pages.
- One Shot leaves out the Game Breakdown and the review's bids and trades lines. The example publisher says drafted or
  pickup only when that kind of slot has pickups, so a One Shot roster reads plain "Regular Game N" and "Counter Pick N".
- Created in the browser on the seeded database, as test leagues: "Multi Draft Pass" (three drafts of 5, 3 and 2 games,
  1 counter pick in the first, bids off) and "One Shot Pass" (7 games, 1 counter pick, no bids, trades or drops). The
  server saved both as built.
- Found on the way, already on main: every new league's League page says "No player has any open standard game
  slots" and the same for counter picks. `DraftFunctions` asks whether any publisher has an open slot, and a new league
  has no publishers yet.

## Step 6: The model publisher

- `minimalPlayerGameTable` and its row take a flag that turns off the Details link, Share and the drop counts (Step 3
  of the slot editor plan).
- Build a publisher on the client from the slot lists and the other settings, with placeholder data, and show it beside
  the Roster step on wide screens and below it on phones.

How it came out (2026-12-20), during Steve's layout pass:

- It shows on Review + Create, not beside Roster: beside the draft and in-season summary on wide screens, above it on
  phones.
- `buildModelPublisher` (`utilities/modelPublisher.ts`, with Vitest coverage) makes an empty publisher from the settings:
  the slot lists in order, the starting budget, and the drop counts, unlimited as -1 as the server sends them. Its name
  is "Example Publisher" and its player is the signed-in user.
- `minimalPlayerGameTable`'s `model` flag hides Details and Share. The drop counts stay, since they show the drop
  settings.
- The slots have the names the Roster and Draft steps give them (2026-12-31), except that a league whose slots are all
  alike, with some for pickups, still reads "Drafted Game N" and "Pickup Game N".
- Once a Multi Draft league has any customized slot, it is created with its slots in the order of their drafts, and the
  ones for pickups last (`getSlotsToCreate`, 2026-12-31). Within a draft they keep the Roster step's order. The Roster step
  doesn't change, so the default names can be numbered differently there.
- A Multi Draft league's example publisher marks the slots for the first draft with a badge. Nothing says which slots
  are drafted in a league with one draft and special slots, since a drafted game goes to whichever open slot suits it, so
  there is no such badge there. Slots that wait for a draft say which, on real league and publisher pages too
  (2026-12-31).

## Step 7: The step in the URL and saved progress

Back and Forward walk the steps, and a refresh or a return visit keeps the form.

### The step in the URL

- A `step` query parameter on the same route (`/create-league?step=draft`), its values the step keys in kebab case
  (`in-season`). Basics leaves it off.
- Next, Previous Step and the header push a history entry. The page watches the query and sets the current step from
  it; `formStepper` stays unaware of the router.
- Every change of the query goes through the rules the header and Next use, so Forward can't skip a check. Moving
  forward needs each step before the target valid and, leaving Basics, the preset applied, with the preset warning if
  its answers changed. A refused move puts the URL back on the current step with a replace.
- A step that can't be reached on load (a shared link, a cleared form, In-Season on One Shot) goes to the furthest step
  that can, with a replace.
- The rule is a plain function in `utilities/stepper.ts` beside `stepIsReachable`, so it gets Vitest coverage.
- The header's visited steps decide what's reachable, so they move out of `formStepper` into the page's state (as a
  `v-model`), where they can be saved with the rest.

### Saving the form in progress

- A composable in `composables/`, used by Create League here and Create Conference in Step 8, each with its own key.
- It saves to local storage on every change: the league name, the preset answers and the applied preset, the settings,
  the drafts, Public, Custom Rules and Test League, and the visited steps.
- What's saved carries a version, the year and the user ID; the key includes the user ID. On load it's discarded,
  rather than used, when:
  - the version differs (bumped whenever the shape of the settings or drafts changes in a deploy);
  - the year differs from the year the page creates;
  - it doesn't parse.
- The version is a constant in the page that uses the composable, beside the call, bumped by hand. It lives only in
  client code: the saved form never leaves the browser, and only the code that wrote it reads it. A build ID that
  changed every deploy would need nothing remembered, but the client has none today, and it would throw away every
  form in progress on every deploy.
- A Vitest test guards against forgetting the bump: it builds a default form and compares its field names, nested
  ones included, with a list recorded beside the version. A field added to or removed from the settings or drafts
  changes the defaults too, since `computePreset` has to fill every required field to type-check, so the test fails
  with a message to bump the version and update the list.
- Cleared when the league is created, and when the manager starts over.
- Two tabs on the same page: the last save wins. No expiry by date; the year and the version cover staleness.

### Resuming

- With a `step` in the URL (a refresh, or Back into the page), a saved form is restored without asking.
- Arriving at `/create-league` without one, with a saved form, Basics shows a notice with a button to resume, which
  restores it and goes to the furthest reachable step, and one to start over, which clears it and leaves the defaults.
  The notice and both buttons are Steve's words (`STEVEWRITES` until then).

Done when the type-check, lint and Vitest pass, and in the browser: Back and Forward walk the steps; Forward after a
preset change shows the warning; a refresh on any step keeps the form and the step; a return visit shows the notice and
both buttons work; creating the league clears what was saved.

How it came out (2026-12-20):

- `formStepper` takes the visited steps as `v-model:visited` and emits every move rather than making it, so the page
  sends each one through `openStep`. Next, Previous Step and the header push the step into the URL; Back and Forward
  arrive through a watcher on the query, and a refused move replaces the URL with the current step.
- `canOpenStep`, `restoredStepKey`, `stepParam` and `stepKeyFromParam` are in `utilities/stepper.ts`, with Vitest
  coverage.
- Every move forward runs Next's checks on the current step, including the header's jumps, which before only needed the
  earlier steps valid.
- Restoring opens the step in the URL if it was visited and applies, without checking the earlier steps' validity: the
  validation groups report it only after they render. The header still won't jump past an invalid step, and Create
  League needs every step valid.
- The saving is `savedForm` in `utilities/savedForm.ts` rather than a composable, since it holds no Vue state. The
  form's shape, defaults and `createLeagueFormVersion` are in `utilities/createLeagueForm.ts` rather than the page, so
  the reminder test can import them.
- While the resume notice is up nothing is saved, so the old form is still there to resume; Next on Basics counts as
  starting over.
- When Forward hits the preset warning and the manager cancels, the URL goes back once the dialog has closed, so for a
  moment it names the step that was refused.
- Checked in the browser on the seeded database: Back and Forward, a refresh on the Draft step, the warning on Forward
  with both answers, resume, start over, a step in the URL with nothing saved, and creating a league ("Step 7 Test
  League", a test league), which cleared what was saved.

## Step 8: Create Conference on the stepper

The same steps. Basics also has the conference name and the primary league name, and Other Options has Custom Rules
Conference. Its own Year to Play selector goes too. It uses Step 7's URL step and saved progress, under its own key.

By 2026-12-20 Create Conference shares the section components, so it has the new Roster, In-Season and Advanced
layouts, and passes the game mode and number of drafts to the preset. What it doesn't have yet, all on Create League:
the number of drafts on Basics, Enable Bids on the Draft step for Multi Draft, the Game Breakdown, the review step with
the example publisher, and the URL step and saved form.

Agreed with Steve on 2026-12-20:

- **One shared component** holds the steps for both pages: `components/shared/leagueCreationStepper.vue`, a
  `<script setup lang="ts" generic>` component, since the saved form carries each page's own fields. It owns the step
  logic Create League has now: the preset and its warning, per-step validation, the step in the URL, the saved form and
  resume, the One Shot sync, the Draft step's Bidding Settings and Game Breakdown, and Review + Create.
- The page owns the whole form as a `v-model`, typed as the shared fields (preset answers, applied preset, settings,
  drafts, visited steps) plus its own. It supplies, through slots, its Basics fields, the Multi Draft note on the Draft
  step, the review's opening explainer, and its Other Options with the "Can't create" alerts and its server error. It
  also passes its route name, saved-form name and version, the year, the resume question, the create button's title
  and the create request itself.
- **Create Conference's own parts:** the heading shows the year ("Create a Conference for the {year} season"), and the
  Year to Play selector and its text go. The "intended for large groups" alert stays above the steps and the primary
  league alert stays on Basics. Review + Create keeps Custom Rules Conference and the "Reminder" alert, with no
  visibility or test league options, since the server makes the primary league public and not a test league. The
  resume question and the review's explainer are `STEVEWRITES` until Steve writes them.
- **The server** checks a conference's drafts with `DraftFunctions.ValidateDrafts`, as it does a league's. Its own
  commit, ahead of the page.
- **Tests:** `ConferenceTests`' two creation tests walk the steps, `NewYearDefaultTests` checks the conference's shown
  year, a new test checks that the conference's saved form is kept apart from the league's, and the screenshot list
  takes each step of Create Conference. The game-mode walks stay in `CreateLeagueTests`, since the steps are shared.

How it came out (2026-12-20):

- The server check is `0ded8580e`, with an integration test beside the other `ValidateDrafts` call sites' tests.
- `leagueCreationStepper` keeps the steps' state itself and takes only the page's own fields as `v-model:page-fields`.
  The settings and drafts reach the page as the arguments of its `create` function, which returns whether it created,
  so the stepper can clear what was saved. The "Can't create" alerts and the server error are the page's, in a
  `review-alerts` slot that is given the steps' validity and the draft problems.
- The saved form is the steps' fields plus `pageFields`, in `utilities/leagueCreationForm.ts` (renamed from
  `createLeagueForm.ts`) with each page's version. Create League's version went to 2, for the new shape.
- Both pages now start from the same hidden defaults (6 players); Create Conference's were for 10, which no one saw,
  since no step after Basics opens before the preset is applied.
- `leagueCreationReview`'s explainer is a slot, and each page brings its own.
- Basics has two slots: `basics`, beside the number of players (Create League's name), and `basics-full-width`, across
  the step above the preset questions. Create Conference puts its names and both explainers in the full-width one
  (Steve's `d4d968217` moved the explainers onto Basics and dropped the Reminder alert).
- Created in the browser on the seeded database: "Step 8 Conference", Multi Draft for 8 players, after a refresh and a
  resume. Its primary league has the two drafts (5 games and a counter pick, then 5 games) and 11 slots the steps
  showed.
- The UI tests' stepper helpers moved from `CreateLeagueTests` to `Ui`, for `ConferenceTests` to share.
- `ConferenceTests`, `CreateLeagueTests`, `NewYearDefaultTests` and `RouteSmokeTests` pass, apart from the known Discord
  Bot contrast and Manage Drafts failures. The screenshot compare of the create pages shows Create Conference rebuilt,
  and Create League changed only in which row the mouse hovers on the Advanced step; axe finds nothing on either.

## Step 9: Tests and screenshots

- UI tests: `CreateLeagueTests`, `ConferenceTests`, `InviteAndPublisherTests` and `HomeTests` walk the steps.
  `NewYearDefaultTests.CreatePagesStartOnTheHighestOpenYear` checks the shown year instead of the select's three
  options. Add tests for the preset warning, a disabled In-Season step on One Shot, the header refusing to jump past
  an invalid step, Back and Forward between steps, and a refresh keeping the form.
- The screenshot list takes one shot per step of each create page.
- An integration test that editing a single-draft league's scheduled date on Edit League keeps it (see Step 1).
- Integration tests, unit tests and Vitest, all passing; screenshot compare against main.
