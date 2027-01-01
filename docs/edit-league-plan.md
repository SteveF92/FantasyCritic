# Edit League with sections

**Status: done** (2027-01-01). Merged into main in `ffed7c8d1`.

## Context

Edit League (`edit-league.vue`) stacks every year setting on one long page with a Confirm Settings button at the end.
The league's own options (name, public, test, custom rules) are in a separate modal on the League page, General League
Options. Now that Start New Year has its own pages, Edit League is only for changes to a year that exists.

This plan turns it into one page with a small sidebar of sections, and brings the modal in as a section with its own
form. It is item 5 of [the stepper plan's order](create-league-stepper-plan.md#whats-left-in-order), apart from Manage
Drafts, which is [the slot editor plan](publisher-slot-editor-plan.md)'s Step 5.

## Decisions

Agreed with Steve on 2026-12-21:

- **A sidebar, not tabs**, in two groups named after the League page's two links:
  - Year-Specific Options: Roster, Draft, In-Season, Advanced Settings (the create steps' names).
  - General League Options: one item.
- **Two saves.** The four year sections share one, since they are one endpoint and check against each other. General has
  its own form, validation, button and errors. Saving one never touches unsaved edits in the other.
- **A save button appears when something has changed** from what was loaded, or is invalid. Undoing the edit by hand
  hides it again.
- **Leaving the page doesn't ask about unsaved changes** (Steve, after trying it). Moving between sections keeps the edits.
- **A finished year shows only General.** Taking an old league private or renaming it is reasonable. The server already
  allows it, and already refuses year settings for a finished year.
- **Opening the page never changes a setting.** Today it can turn bids on (Step 1).
- **A One Shot league can stop being one**: by turning on bids, adding drops or trades, or adding a draft. A warning box
  comes before that can be saved, because it raises fairness questions once people have drafted.
- **Manage Drafts stays its own page.** A multi-draft league's Draft section keeps its link there.
- **League Year Name** goes at the top of Roster.
- **The section is in the URL**, so the League page's two links each open their own.

### Accepted after review

- Saving stays on the page rather than going to the League page.
- The One Shot warning is a confirm dialog when Confirm Settings is clicked, not an alert in the page.

Changed on 2026-12-23:

- **Enable Bids always shows on this page**, for a league with one draft too, whether bids are on or off. The create and
  renew pages keep their own rules for when to ask.
- **Turning bids off puts the minimum bid and bidding system back to what's saved**, since it hides them. A league can
  turn bids on and off through the year and keep both.

## How One Shot works

One Shot isn't stored. `LeagueYear.OneShotMode` works it out: at most one draft, bids off, no drops or super drops, no
trades, and the draft filling the whole roster. So nothing has to be converted, and the server needs no new rule. Three
things in the client get in the way:

- In-Season is hidden for a One Shot league.
- The page keeps the draft's numbers equal to the roster's (`syncOneShotDraft`). After the draft, that makes any change
  of roster size fail, since the server refuses to change the number of drafted games.
- `leagueInSeasonSettings.vue` turns bids on by itself whenever its game mode becomes Standard. If the page worked out
  the mode from the form, turning on trades alone would turn on bids too.

## Workflow

One step at a time: build and test it, commit it alone, then stop for review. All new site text is `STEVEWRITES`, apart
from words already on the site.

## Status

| Step | State |
|---|---|
| 1 Opening the page changes nothing | Done |
| 2 The sidebar and the year's save | Done |
| 3 General League Options | Done |
| 4 Leaving One Shot | Done |
| 5 Tests and screenshots | Done |

---

## Step 1: Opening the page changes nothing

`leagueInSeasonSettings.vue` turns bids on when created, for a league with one draft and bids off that isn't One Shot
(OB2 and FB6 in [the final review](vue3-final-review.md)). Its two watchers do the same when the mode changes.

- Take all three out of the component. The create and renew pages keep the behaviour, moved to
  `leagueCreationStepper.vue`, if their presets don't already cover it. Renewing such a league under last year's rules
  is the case to check.
- The component shows Enable Bids for a multi-draft league, as now, and for any league that was loaded with bids off.

Done when a league with one draft and bids off opens and saves with bids still off, and the create and renew UI tests
pass.

How it came out (2026-12-21):

- Nothing had to move to the stepper: every preset already sets bids for its mode.
- Renewing such a league under last year's rules was inconsistent. Bids stayed off, with In-Season pointing to a checkbox
  on the Draft step that wasn't there, and a page refresh turned them on. Now they stay off, and the Draft step shows
  Enable Bids for that league.
- The checkbox stayed on the page after it was ticked, and went once the league had been saved with bids on. Since
  2026-12-23 it always shows.

## Step 2: The sidebar and the year's save

- **The sidebar** is a plain list of links in the page, not `sidebarLayout`, which is for a page's actions. On a phone it
  stacks above the section. Each item shows whether its section has changes or a problem.
- **Every section stays mounted**, as the stepper's steps do, so hidden ones keep their fields and validation. Each has
  its own `validationGroup`, so a problem can be traced to its section.
- **The save bar** sticks to the bottom of the year sections, with Confirm Settings, the problems list and the server's
  error.
- **Tracking changes** compares the form with a copy of what was loaded, in a plain function with Vitest coverage. It
  ignores the order of tags, and treats empty and missing values as the same. An invalid number of games never reaches
  the settings, so the bar also shows when a field is invalid.
- **After saving**, the year's settings load again, since new slots get their IDs from the server. A second save without
  that would send those slots as new again.
- **Leaving** asks through `useConfirm` in the page, and through the browser's own prompt when closing the tab. The same
  check covers changing the league or year in the URL, which reuses the page.
- **From the final review**: clearing Counter Pick Deadline, or emptying a drop limit and then ticking Unlimited, is
  refused with a raw server message (FB8). Both get a check in the page. A league already outside the limits (OB5) can
  now see which section is the problem.

Done when each section saves, a hand-undone edit hides the bar, and leaving with changes asks.

How it came out (2026-12-21):

- `sectionNav.vue` (generic) is one headed group of links; Step 3 adds the second. `editLeagueForm.ts` says which sections
  have changed. The section is in the URL as `?section=in-season`.
- A prompt before leaving with unsaved changes was built, and Steve took it out: it isn't worth blocking navigation for.
- The sections are the site's outlined pills, which Steve picked over a boxed list, in a column beside the settings. Below
  992px they're a dropdown instead (`sectionDropdown.vue`), named for the current section and marked when another one has
  changes or a problem. Wrapping rows of pills were tried first, and took too much of a phone's screen.
- Advanced Settings shows the create pages' rows. That was the collapse's last use, so the setting that chose between
  them is gone from `leagueAdvancedSettings.vue` and `advancedSetting.vue`.
- League Year Name is the create pages' field, whose hint has one more sentence than the page's own had.
- Until Step 4, a One Shot league lists only Roster and Advanced Settings: the page hid the other two before as well.
- The two checks for FB8 are in the shared sections, so the create and renew pages have them too. A drop limit below 0 is
  now caught in the page as well.
- Controls keep clear of the save bar when tabbed to.
- The tests that could have waited for Step 5 are in already: a second save, undoing by hand, and emptied fields.

## Step 3: General League Options

- `changeLeagueOptionsForm.vue` becomes a section component in `leagueSettings/`, with the Discord warning, its Change
  Settings button and its message after saving. The modal goes.
- It uses the league the page has loaded. After it saves, only the league is refreshed, not the year's form.
- For a finished year, the page shows only this section, whatever the URL asks for.
- The League page's General League Options link opens the page here, still for finished years too. Year-Specific Options
  opens Roster.
- The page's heading becomes Edit League, its browser title, since it's no longer only the year's settings.

Done when either form saves while the other has unsaved edits and those edits survive, and a finished year's league can be
renamed and made private.

How it came out (2026-12-21):

- The section is `generalLeagueOptions.vue`, at `?section=general`. After it saves, the page puts the saved options on its
  league itself rather than loading the league again, so that can't fail.
- Its Change Settings button appears once something has changed, as the year's does. Both use a new generic `saveBar.vue`.
- An emptied League Name now shows an error, as on Create League. The modal only disabled its button.
- A line sets its pill apart from the year's, in place of a heading, and the pill is named General League Options.
- Steve renamed the year's group to "Settings for 2027". The League page now has one link for a manager, Change League
  Options, which opens Roster, or the league's own options for a finished year.
- The tests for both forms at once and for a finished year are in already, and `LeagueHeaderTests` uses the page. The
  finished year is planted in the page's response, since a new league can't be in one.

## Step 4: Leaving One Shot

- In-Season shows for a One Shot league. The Draft section shows its numbers of games and counter picks, and
  `syncOneShotDraft` goes.
- A client function mirrors `LeagueYear.OneShotMode` for the form, with Vitest coverage. The sections use it for what
  they show, so the bidding settings on Advanced Settings appear once the form is no longer One Shot.
- If the league was One Shot when loaded and the form isn't, saving asks first. Raising the roster size without the games
  to draft counts too: with no bids, nothing could fill the extra slots.
- Manage Drafts asks the same before adding a draft to a One Shot league. That page doesn't work until the slot editor
  plan's Step 5, so its warning is built there.
- Steve to look at Roster's help text: it says the draft is chosen "on the next step", and that a One Shot roster is also
  the number of games drafted. Neither is always true here.
- An integration test: a One Shot league that has drafted turns on bids and gains a roster slot, and a bid is processed.

Done when that test passes and the page can make the same change, with the warning.

How it came out (2026-12-21):

- `isOneShot` in `editLeagueForm.ts` mirrors the server. The warning is a dialog when Confirm Settings is clicked.
- Resizing a One Shot league takes two edits now, the roster and the draft. It only asks if they're saved apart.
- Lowering Total Number of Counter Picks below the draft's own number can be saved, and only stops the draft from
  starting. That was already so for a league that isn't One Shot, whose draft never followed the roster.
- `leagueInSeasonSettings.vue` no longer takes a game mode. The create pages disable its step for One Shot.
- The browser tests for leaving One Shot and for resizing are in already.
- Manage Drafts' warning is noted in the slot editor plan's Step 5.

## Step 5: Tests and screenshots

- `LeagueSettingsTests` walks the sections. New tests: changes and the save bar, both forms at once,
  a finished year, and leaving One Shot.
- The date test the stepper plan left for here: editing a single-draft league's scheduled date keeps it.
- `LeagueHeaderTests.ChangeLeagueOptionsRenamesAndPublishes` moves from the modal to the page.
- A screenshot of each section, and the compare against the commit before Step 1.

How it came out (2026-12-22):

- Only the date test and the screenshots were left; earlier steps had added the rest.
- `edit-league` is captured in each section, and once with an edit and an emptied field.
- The compare against `dae688b29` covered every page. What changed is Edit League, Renew League's new message, the League
  page's link and its old modal. The rest was noise: a button or row under the mouse on one side. Manage Drafts can't
  be captured until the slot editor plan's Step 5.
- The new capture is axe's first of a field error, whose dark red failed colour contrast. That was the whole site's
  `text-danger`, so it's now `#ff7c7c` everywhere, which Steve picked.
- The save bar covered the field being typed in when it appeared or grew just below it. `saveBar.vue` now scrolls the
  page to keep the field and its error clear.
