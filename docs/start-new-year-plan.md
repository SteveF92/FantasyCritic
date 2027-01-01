# Start New Year on the stepper

**Status: done** (2027-01-01). Merged into main in `ffed7c8d1`.

## Context

Item 3 of "What's left, in order" in [the stepper plan](create-league-stepper-plan.md). Today Start New Year is a modal
(`addNewLeagueYearForm.vue`, and `addNewConferenceYear.vue` for a conference) with a year selector. Its button creates
the year at once, copying last year's settings, and opens Edit League to change them. Two problems with that, beyond the
modal itself:

- A league's new year keeps only its first draft (`FantasyCriticService.AddNewLeagueYear`), so a multi-draft league
  comes back as a single draft.
- The year exists, with last year's settings, before the manager has looked at any of them.

The new version is a page on the create stepper. Nothing reaches the server until the last step. The steps start from
last year's settings, and the manager walks every step to review them before the year is created.

League first, then conference.

## Decisions

Agreed with Steve on 2026-12-20.

- **Pages, not modals.** Start New Year on the league page (sidebar and bottom bar) goes to a Start New League Year page;
  Add New Conference Year on the conference page goes to a Start New Conference Year page. Both modals go.
- **The steps are Create League's**, on `leagueCreationStepper`: Basics, Roster, Draft, In-Season, Advanced Settings,
  Review + Create.
- **Basics starts with one question: "Do you want to start with the same rules as last year?"**
  - Yes: the later steps are filled from last year's settings and drafts. Basics then has nothing else but the league
    year name.
  - No: Basics shows Create League's preset questions, and the preset fills the later steps as it does there.
  - Changing the answer after leaving Basics, or changing a preset answer under No, replaces the later steps, with the
    warning Create League gives for a preset change.
- **Every draft carries over**, with its name, games and counter picks to draft, order modes and "counter picks must be
  from this draft". **Their dates are cleared**, since last year's dates are in last year; the Draft step is where to set
  new ones.
- **The year is the highest one open to the league**, shown, not chosen, as on the create pages.
- **The server sees one request at the end**, carrying the settings and drafts, as Create League's does. It checks them
  the way it checks a new league's.

### Also agreed

Proposed and confirmed by Steve on 2026-12-20.

- **"Last year" means the league's most recent year**, as today, not necessarily the year before.
- **The question has no default.** Next on Basics waits for an answer, so the choice is made on purpose.
- **Under Yes, the game mode follows last year's**: One Shot if last year was one, Multi Draft with last year's number of
  drafts if it had two or more, otherwise Standard. The steps show what that game mode shows.
- **Under No, the game mode and number of drafts start from last year's**; the number of players and experience level
  start empty, as on Create League.
- **The step is in the URL and the form is saved as it goes**, as on the create pages, under a key per league (and per
  conference), so two leagues' new years don't share one saved form.
- **After starting, the page opens the new year's League page** (or Conference page), not Edit League. Edit League goes
  back to being for changes during the year. This retires the "Edit League after Start New Year" item in
  [the Vue 3 final review](vue3-final-review.md) for new years.
- **Last year's settings are copied on the server**, which already knows how to: `LeagueOptions.CopyForNewLeagueYear`
  swaps a scoring system the new year doesn't support for that year's default, and the two dates are month and day,
  which the server places in the new year.

### Legacy settings

Some settings are still allowed but no longer recommended. A league that still has one gets told so on the step that
shows it, so that starting from last year doesn't quietly carry it forward. Steve writes the words in Step 3. The list:

- the 90+ Points Rule set to anything but 1 (the setting's own text calls the others a "legacy feature");
- Handling of Ineligible Games on Roster set to Case by Case Basis (already a warning when it's chosen).

Not the Tiebreak System: Lowest Projected Points has always been the default, so a league on another one chose it.

## Workflow

- Branch: `slot-editor`, with the rest of the slot and stepper work.
- Commit this plan first, and again whenever it's revised.
- One step at a time: build, test, commit, then stop for review.
- New words the site shows use the `STEVEWRITES` marker, listed in the reply (see CLAUDE.md). The question on Basics is
  Steve's. Its two answers, the page headings (with the year), the warning when the answer changes, the review's
  explainer, the resume question and the legacy callouts are markers until Steve writes them. Start New Year and Add New
  Conference Year stay as the create buttons' titles.

## Status

| Step | State |
|---|---|
| 1 Server: a league's new year from chosen settings | Done: `NewLeagueYearStartingPoint` and `StartNewLeagueYear`, with `NewLeagueYearTests` |
| 2 The Start New League Year page | Done: `start-new-league-year.vue` on the stepper, with `StartNewLeagueYearTests` |
| 3 Legacy settings callouts | Done: `legacySettings.ts`, a triangle on each legacy value, and a keep-or-recommended alert on Advanced Settings |
| 4 Server: a conference's new year from chosen settings | Done: `NewConferenceYearStartingPoint` and `StartNewConferenceYear`, with `NewConferenceYearTests` |
| 5 The Start New Conference Year page | Done: `renew-conference.vue` on the stepper, with `RenewConferenceTests`; the old modal and endpoints are gone |
| 6 Tests and screenshots | Done |

---

## Step 1: Server: a league's new year from chosen settings

Added beside today's endpoints, which go in Step 2 with the modal, so every step builds.

- **A GET for the starting point**, for the league manager: the year the league would start (the highest open to it,
  from today's `AvailableYears` logic, beta years included), last year's settings copied for that year, and last year's
  drafts without dates. Nothing when no year is open. Its slots have no IDs, since the new year's slots are new.
- **A POST that starts the year**: the league, the settings request and the drafts, like `CreateLeagueRequest`. It
  refuses what today's endpoint refuses (a year the league already has, a conference's league, a year not open), then
  checks the settings and drafts as Create League does: only new slots, at least one draft, the totals within the roster,
  `LeagueOptions.Validate` and `DraftFunctions.ValidateDrafts`. `CreateLeagueRequest` and `CreateConferenceRequest`
  already repeat those request checks word for word; they move into one shared place that all three use.
- **The service** builds the options from the request, every draft from the request, the league year name, and last
  year's active players as today, and calls `AddNewLeagueYear` on the repo.
- **Integration tests** (there are none for a new year today): the GET returns the open year, last year's settings with
  fresh slots and every draft without dates; the POST starts a year with changed settings and three drafts, and the
  League page's data shows them; it refuses a conference's league, a year the league has, and drafts that overfill the
  roster.

Done when the integration tests pass and the API clients are regenerated.

How it came out (2026-12-20):

- `LeagueManager/NewLeagueYearStartingPoint/{id}` returns `NewLeagueYearStartingPointResponse`: the year, and the
  settings and drafts in the shape of the request that starts it (`LeagueYearSettingsRequest` and `DraftSettingsRequest`),
  so the page can send them back as they are. Built from `CopyForNewLeagueYear`, then the slots lose their IDs and the
  two dates are placed in the new year. With no year to start it answers 400 with no message.
- `LeagueManager/StartNewLeagueYear` takes `StartNewLeagueYearRequest`; `FantasyCriticService.StartNewLeagueYear` makes
  the checks Create League makes and saves every draft and the league year name, which the repo's new-year insert now
  writes (the conference paths pass none, as before).
- The repeated request checks are `LeagueYearSettingsRequest.CheckNewLeagueYear(drafts)`, used by both create requests
  and the new one. The draft list Create League built is `BuildNewDrafts`, shared with the new year.
- The years a league can start are worked out in one place for `AvailableYears` and both new endpoints. On the way it
  stops offering a beta tester a beta year the league already has.
- The tests need a league with a year before the open one, and the local database has one open year. The test factory's
  `OpenPreviousYearForCreation` wraps `IFantasyCriticRepo` in `PreviousYearOpenRepo`, which reports the year before the
  first open year as open too, so `NewLeagueYearTests` makes its leagues there and starts the open year. Nothing is
  written to the database to do it, but those test leagues do sit in the previous year.

## Step 2: The Start New League Year page

- **The stepper takes a starting point.** `leagueCreationStepper` gets the Basics question and, for Yes, fills the later
  steps from the starting point the page passes in. It takes a route location with params, not just a route name, since
  this page's URL has the league in it. Create League and Create Conference don't pass a starting point and are
  unchanged.
- **The page**, `start-new-league-year.vue` at `/start-new-league-year/:leagueid`: loads the starting point, shows the
  year in its heading, the league year name on Basics under Yes, and sends the POST on Review + Create. Its saved form
  has its own version and a key with the league ID.
- **Start New Year** in the sidebar and bottom bar goes to the page. `addNewLeagueYearForm.vue`, the old
  `AddNewLeagueYear` endpoint, its request and `LeagueManager.AvailableYears` go.
- **UI tests**: `NewYearDefaultTests.StartNewYearStartsOnTheHighestAvailableYear` checks the page's heading instead of
  the modal's select. A new test starts a year under Yes, changing one setting on the way, and one under No.

Done when the type-check, lint and Vitest pass, and in the browser on the seeded database: a Standard, a Multi Draft and
a One Shot league each start a new year under Yes, with their drafts carried over; one starts under No; a refresh on any
step keeps the form; and the create pages still behave as before.

How it came out (2026-12-21):

- `leagueCreationStepper` takes `pageRoute` (a route location, which may carry params) in place of `routeName`, and an
  optional `startingPoint`: last year's settings, drafts and game mode. With one, Basics asks the question as radio
  buttons, then shows the preset questions under No, or only the page's own Basics fields under Yes. Leaving Basics
  under Yes fills the later steps with a copy of the starting point and sets the game mode, and the number of drafts for
  Multi Draft, to last year's.
- The saved form holds the answer and the answer last applied (`sameRulesAsLastYear`, `appliedSameRulesAsLastYear`).
  A changed answer asks with its own warning; a changed preset under No asks with Create League's. That changed the
  create pages' saved form, so their versions went up: Create League to 3, Create Conference to 2.
- The starting point response gained `OneShotMode`, last year's `LeagueYear.OneShotMode`, so the page doesn't repeat
  the server's One Shot rule. Multi Draft is two or more drafts.
- Under No, the experience level starts on Standard, as on Create League, since the option cards always have one
  chosen.
- The league year name is a page field, beside the player count under No and alone under Yes, with Edit League's label,
  placeholder and hint. It goes into the settings when the request is sent, so applying a preset doesn't clear it.
- The seeded database has no league that can start a year, so the browser check is the UI tests: their fixture opens
  the year before the open one, as `NewLeagueYearTests` does (`UiTestBase.CreateFactory`). They start a Multi Draft year
  and a One Shot year under Yes and a year under No, and check the sidebar action, a refresh and the warning. The
  league case of `NewYearDefaultTests` moved there.

Wording (2026-12-21, Steve): the page is Renew League. Its heading, tab title, final button and review alerts say so;
Start New Year stays on the sidebar and bottom bar that open it. The page moved with it to `renew-league.vue` at
`/renew-league/:leagueid` (route `renewLeague`, UI tests `RenewLeagueTests`); the API keeps its `StartNewLeagueYear`
names.

## Step 3: Legacy settings callouts

Steve writes the words for the two legacy settings above. Then a callout on the step that shows each one, and on Review +
Create, when the settings hold one. The rule for each is a plain function with Vitest coverage, so Edit League can use
it later if wanted.

How it came out (2026-12-21, with Steve):

- The rules are `legacySettings` in `utilities/legacySettings.ts`, with Vitest: the 90+ Points Rule at anything but 1, and
  Case by Case Basis outside a One Shot league, which hides that setting. `withDefaultsFor` puts them back on the
  defaults.
- Each legacy value gets a triangle beside it in the value's colour, on every page that shows Advanced Settings (beside
  the label on Edit League, which shows no values). The 90+ Points Rule has its own alert, as Case by Case had.
- On the create steps, any legacy setting that's on brings an alert to the bottom of Advanced Settings with two buttons,
  like the resume prompt: keep it, or go back to the recommended options. Next Step waits for one. It's one saved flag:
  choosing a legacy option on Advanced Settings, or choosing on Basics, asks again. Steve chose this over a checkbox,
  which didn't read well inside the orange alert. The create pages get it too; their presets never choose a legacy
  option.

## Step 4: Server: a conference's new year from chosen settings

As Step 1, for the conference manager: a GET with the starting point from the primary league's most recent year, and a
POST that adds the conference year and starts the primary league's year from the chosen settings and drafts, in one
transaction as today. The active players carry over as today. Renewing the conference's other leagues is unchanged: they
copy the primary league's new year, drafts and dates included. Integration tests as Step 1's, plus that a league renewed
afterwards gets the chosen settings.

How it came out (2026-12-21):

- `Conference/NewConferenceYearStartingPoint/{id}` answers with Step 1's `NewLeagueYearStartingPointResponse`, made from
  the primary league's year in the conference's most recent year. `Conference/StartNewConferenceYear` takes
  `StartNewConferenceYearRequest`: the conference, the settings and the drafts. Both need Fantasy Critic Plus, as adding a
  conference year does today, so the page finds that out when it loads rather than at its last step.
- Both use Step 1's code, moved to where they can: `NewLeagueYearFunctions.CheckNewLeagueYear` (which `CreateConference`
  now uses too, in place of its own copy), `LeagueYearSettingsRequest.ToNewLeagueYear`, and `GetYearsThatCanStart` on the
  base controller.
- The repo's new `AddNewConferenceYear` overload only writes. The old one, which looks up last year itself and copies it,
  stays until Step 5 with its endpoint.
- Who carries over is unchanged: the conference's active players, and for the primary league, the players who had a
  publisher in it.
- A beta tester can start a conference's beta year, as for a league. Today `AvailableYears` offers it and the POST refuses
  it. Adding or renewing the conference's other leagues still waits for the year to open for creation.

## Step 5: The Start New Conference Year page

As Step 2: `start-new-conference-year.vue` at `/start-new-conference-year/:conferenceid`, the conference and primary
league names shown on Basics, Add New Conference Year in Manager Actions going to it, and `addNewConferenceYear.vue`, the
old endpoint, its request, and the old `AddNewConferenceYear` in the service and repo going.
`ConferenceController.AvailableYears` goes too if nothing else uses it.
`NewYearDefaultTests.AddNewConferenceYearStartsOnTheHighestAvailableYear` checks the page, and a new test starts a
conference year.

How it came out (2026-12-21):

- The page is Renew Conference, to match Renew League: `renew-conference.vue` at `/renew-conference/:conferenceid` (route
  `renewConference`). Add New Conference Year stays in Manager Actions as the way in, and after renewing, the page opens
  the conference's new year, where Renew A League for New Year is.
- Basics shows the conference and the primary league, and the old modal's paragraph about the primary league's settings
  going to every league renewed after it. The league year name is there too, for the primary league only; its field is now
  `leagueYearNameField.vue`, shared with Renew League. The rest of the words are Renew League's or Create Conference's.
- `addNewConferenceYear.vue`, `Conference/AddNewConferenceYear`, `Conference/AvailableYears`, `NewConferenceYearRequest`
  and the old service and repo methods are gone.
- The conference case of `NewYearDefaultTests` moved to `RenewConferenceTests`, whose fixture opens the year before the
  open one. They start a year under last year's rules and under a fresh start.

## Step 6: Tests and screenshots

The screenshot list takes each step of both pages, and drops the two modals. Integration tests, unit tests, Vitest and
the UI suite pass, apart from the known failures in the stepper plan; screenshot compare against the commit before Step 1.

How it came out (2026-12-21):

- Both pages are captured by a fixture of their own, `RenewScreenshotTests`, whose apps open the year before the open
  one: Basics before and after each answer, then every later step on last year's rules. The league has both legacy
  settings, so its Advanced Settings shows the callouts. axe finds nothing on either page.
- The two old modals were never in the list, since the seeded database has no year left to start.
- Integration (417), unit and Vitest (293) tests all pass. The UI suite passes 242 of 250; the other 8 are the known
  failures, 4 on Manage Drafts and 4 on the Discord Bot button's contrast.
- Compared with cfae98da3, the commit before Step 1, no page or modal changed apart from the two new pages. The create
  steps are the same, as their presets never choose a legacy setting. The run ends in one failure, Manage Drafts' known
  error.
