# Client refresh (second pass)

The TypeScript conversion ([typescript-conversion-plan.md](typescript-conversion-plan.md)) finished the move
to Vue 3, bootstrap-vue-next and Bootstrap 5. This pass leaves the transition period behind: make the best
codebase we can with the packages we have now, instead of one that imitates Vue 2, Bootstrap 4 and
BootstrapVue 2.

This isn't a redesign, and the user experience shouldn't really change. Think of it as a mid-model refresh:
where Bootstrap 5's defaults are no worse than what we have, take them, and accept the light visual
update that comes with them.

The work stays on `vue3-migration`. The plan is written a step at a time: each step's details are
filled in when we reach it, then built, tested, committed and reviewed before the next.

## Goals

1. Remove packages and tooling we don't need any more.
2. Simplify the markup: remove elements that do nothing.
3. Make the markup semantic: the right element in the right place.
4. Move the page column (`<div class="col-md-10 offset-md-1 col-sm-12">` and its variants) up into
   `App.vue`. Done in step 6.
5. Make the league tag selector on the create pages work on phones. Done in step 2.
6. Build repeated code into components, composables or helpers.
7. Simplify the CSS and SCSS. Take Bootstrap 5's defaults where they aren't worse, instead of keeping
   Bootstrap 4's.
8. Look into file-based routing. Adopted in step 5.
9. Catch what the first pass missed, especially patterns settled late in it that earlier pages don't
   follow.
10. More unit, component and UI tests.

### Out of scope

- **Breaking API changes.** They stay in [api-breaking-changes-plan.md](api-breaking-changes-plan.md),
  together with removing the obsolete `PublisherGameViewModel.Linked`.
- **A redesign.** New layouts, new colours or new flows.

## Decisions so far

- **Composables are allowed now** for helpers that hold state (a request's busy and error state, ignoring
  stale responses). Components stay on the Options API and call them from `setup()`. Pure functions still
  go in `utilities/`.
- **The Composition API only where the Options API can't do it.** A component uses
  `<script setup lang="ts">` only for something the Options API truly can't do, such as a generic
  component. `components/generic/multiselect.vue` is the first: its `generic="T"` lets each caller keep
  its own object type.
- **Components are filed by where they're used** (2026-11-29). `generic/` knows nothing about Fantasy
  Critic, `shared/` is used by more than one page group, and each page group has its own folder (`league/`,
  `leagueSettings/`, `conference/`, `royale/`, `home/`, ...) with its own `modals/`. Only the app shell
  (`topNavBar`, `footerModule`, `toastHost`) sits at the top level. The full list is in
  `docs/client-components-folders-plan.md`.
- **One page column** (step 6). Every page sits in `App.vue`'s `col-md-10 offset-md-1` column, with no
  opt-out. A page that turns out to need another width gets a layout then.
- **Bootstrap 4 values** (gutters, container widths, font stack, square buttons) are decided one group
  at a time in step 10, not up front.

## Where we start (2026-11-22)

- 43 of 44 views open with a column wrapper: `col-md-10 offset-md-1 col-sm-12` (41), `col-lg-10
  offset-lg-1` (about 16, some with `text-well`), and one-offs on Welcome and nested `col-10 offset-1`
  blocks. Admin Console has none.
- `scss/bootstrap-overrides.scss` is about 320 lines, nearly all of it keeping Bootstrap 4 behaviour.
  `scss/custom-bootstrap.scss` sets about 45 variables to Bootstrap 4's values. The overrides are
  load-bearing: `.form-group` has 197 uses in 70 files, `plain-check` 38, `input-group-btn` 12,
  `form-row` 7, and many templates put columns outside a `.row` or use `.row` as a plain flex wrapper.
- `css/site.css`, `footer.css` and `modal.css` are plain CSS imported globally from `App.vue`.
- 149 raw `<div class="alert">` against 136 `<b-alert>`; 85 components show `errorInfo` the same way.
  105 `<br>`. No `<nav>` or `<header>`, one `<section>`.
- Routes are hand-written in `router/routes.ts` (43 named routes, 524 lines). Typed routes
  (`RouteNamedMap`, from the first pass's step 16) were never done.
- Client tests: 9 Vitest files, one of them a component test. The UI suite covers the main flows.

## Principles

- **Removing a Bootstrap 4 override is not a visual change.** Fix the markup that depends on it, delete
  the rule, and the screenshots don't move. Taking a Bootstrap 5 default *is* a visual change. Keep the
  two in separate commits so they can be reviewed differently.
- **Every visible change is logged** in [Found along the way](#found-along-the-way), as in the first pass.
- **Foundations before the page pass.** Routing, the page layout and the shared components decide what
  every page looks like, so they come first, and each page is reworked once.
- **Tests come with the work:** Vitest tests for each new component, composable or helper; UI tests and
  an accessibility scan for each page family in the page pass.

## Steps

### Phase A: quick wins

#### 1. Packages and tooling

**Done** 2026-11-22 (c4db9eb6b).

Decided:

- **One Vite config.** `vite.config.js` absorbs `vite.build.config.js`, `vite.client.config.js` and
  `vitest.config.js`. The default mode serves over HTTPS with the dev certificate and proxies to local
  Web; `--mode client` proxies to production on port 5001; the build has no server settings; the Vitest
  settings sit in the same file. The certificate is read only when it's needed, which is why the build
  used to have a file of its own. It stays JavaScript: as TypeScript it would need `@types/node` and a
  second tsconfig to be checked at all.
- **`npm run preview`** serves the last build against production (`--mode client`), as the Vue 3
  upgrade's notes used it.
- **Delete** `jsconfig.json` (`tsconfig.json` has the same path), and the unused fonts: Raleway, imported
  in `custom-bootstrap.scss`, and Material Icons, loaded in `index.html`. Every page fetched them and none
  used them. Roboto stays for now (see step 10).
- **`index.html`:** points at `main.ts`, not `main.js`; drops the Internet Explorer `X-UA-Compatible` tag
  and a stray `data-react-helmet` attribute.
- **ESLint:** drop the block of Vue 3 deprecation rules that `flat/essential` already turns on, the
  unused `__dirname` and `process` globals, and the `--ext` flags the flat config doesn't need.
- **Stale wording:** the `tsconfig.json` comments and redundant options, the `.esproj`'s "Vue 2", and
  CLAUDE.md's Frontend section.

Kept or moved:

- **`vue-multiselect` stays.** bootstrap-vue-next has no searchable multi-select, and building one is
  new UI, not a quick win. Its styling goes on step 9's list.
- **vee-validate stays, with `@vee-validate/rules` and `@vee-validate/i18n`.** It's the usual choice in
  Vue, and i18n is its documented source of messages for string rules. What needs fixing is how we use
  it, which goes on step 3's checklist.
- **Stylesheet order** moves to step 8. `bootstrap-vue-next.css` is imported in `main.ts` after `App`, so
  it loads after our overrides and site CSS. Putting it straight after Bootstrap is the clear order,
  but it could change what wins, and there's no screenshot check until step 4.
- **Lazy-loaded routes** move to step 5. `routes.ts` imports all 45 views, so the app is one 2 MB
  script.

`luxon` stays.

#### 2. League tag selector on phones

**Done** 2026-11-22 (dbe5a2b7a).

At phone width the create pages scroll sideways because the two tag columns don't fit (logged in the
first pass, step 10). `leagueTagSelector` is used once, in `leagueYearSettings`, so this covers both
Create League and Edit League. At 375px the page is 550px wide: the lists sit side by side in a flex
row and size to their badges, and the longer badges wrap under the drag icon.

Decided:

- **Stack the lists below `md`:** a `row g-2` with a `col-12 col-md-6` for each list. From `md` up they
  stay side by side, but at equal widths; today each list is as wide as its longest badge.
- **A Ban or Allow button on every tag**, at the end of its row, at every width. It's the way to move a
  tag on a phone, and drag and drop has no keyboard equivalent either. Its accessible name includes the
  tag ("Ban Port"). A banned tag goes on the end of the banned list, as a drop there would; the allowed
  list is always in the store's order, as now.
- **Touch drag waits for a long press** (Sortable's `delay` with `delayOnTouchOnly`). With the lists the
  full width of a phone, a drag that starts on touch would take every swipe over them, and the page
  couldn't scroll. The mouse drags at once, as now.
- **The tag row is a flex row** (icon, badge, button), so a badge no longer wraps under its icon. A long
  badge's text wraps inside it instead, so the button stays in the row.
- **The drop limits table** on the same pages was the other thing wider than a phone: it had
  `table-small`, which isn't a Bootstrap class, so it kept the full cell padding. It's `table-sm` now.

Tests: a Vitest component test for the buttons; a UI test that bans and allows a tag on a phone-sized
Create League page, checks the page doesn't scroll sideways, and creates the league with the change; and a
UI test that drags a tag between the lists with the mouse.

As built:

- `delay-on-touch-only` has to be bound (`:delay-on-touch-only="true"`). vue-draggable-plus passes its
  attributes to Sortable as they are, so the bare attribute arrives as `""`, which is false, and the mouse
  waited for the long press too.
- `Ui.DragAsync` releases just inside the target's top edge. That reorders one list but doesn't move a
  tag into the other, so the drag test has its own helper that rests over the middle of a row first. A
  drag through the browser pane's tool doesn't start a native drag at all, so it can't check this by hand.
- **`CreateLeagueTests` had been failing since 2026-11-15**, when the create page gained its "Select
  Preset" step and lost its "Game Settings" heading. `StartAsync` now presses Select Preset and waits for
  "Select a different preset".

#### 3. List the late conventions

**Done** 2026-11-22 (1c63e2a4b). The checklist below was brought up to date on 2026-11-29, after step 7.

A survey, not a code change. Go through the first pass's Conventions and its log from step 9 on, and list
what later steps did that earlier ones don't. For example: disabling a submit button while its request
runs, clearing errors when a modal opens or closes, rejecting names of only spaces, `type="number"` for
numbers, labels pointing at their inputs, ignoring stale responses. The result is the checklist the page
pass (step 11) applies to each page. Anything that's a straight search-and-fix gets fixed here.

Surveyed 2026-11-22: the first pass's Conventions and its log from step 9 (Critics Royale) on, then a
search of `src/` for each habit. Most of what's left is request handling (catching, busy state, stale
responses), which step 7's request composable is for, so the page pass fixes those by adopting it rather
than by hand here.

**Fixed in this step** (no visible change except where the log says):

- **Labels point at their inputs.** Every `<label for>` that named a missing id now has its control:
  `leagueYearSettings`'s five system selects, the conditional drop select in `bidGameForm` and
  `currentBidsForm`, `proposeTradeForm`'s publisher and message, the year on `createLeague` and
  `createConference` (`intialYear`), `royalePurchaseGameForm`'s search box. `manageDrafts`' ten labels
  and the override checkboxes in the bid, claim and draft forms have ids too.
- **vee-validate:** the fields named `bidAmount`, `gamesToDraft-0` and `counterPicksToDraft-0` have a
  `label`, so their messages say "The Bid Amount field". Every field's error has an id, and its input
  points at it with `aria-describedby`. (Step 1 counted 2 fields that did this; there were none.) The
  three bid modals each had `id="bidAmount"`, so the edit and counter pick modals' labels pointed at the
  bid form's box; they're `editBidAmount` and `counterPickBidAmount` now, and `BidTests` finds the box by
  its label.
- **Names of only spaces:** `createRoyalePublisherForm`, `royaleChangePublisherNameForm`,
  `managerEditPublishersForm` and both `manageDrafts` forms disable their button for a blank name and send
  it trimmed, as the late forms do.
- **Clickable icons are buttons:** the remove icons in `proposeTradeForm`, as `font-awesome-button`s
  with an aria-label.
- `tradeSummary`'s comment box had `aria-describedby="emailHelp"`, pointing at nothing; it has an
  aria-label instead.

**Checked and already done everywhere:** numbers are `type="number"`; every `b-alert` has a
`model-value`; no `_rowVariant`; every `aria-controls` names a real id; no `encodeURI`'d queries; no
`@input` on `vue-multiselect`. Wrong `:key` fields are type errors now, so none are left.

**The checklist for step 11.** Components are named as they were on 2026-11-22; pages are now kebab-case
files in `pages/` (`masterGames` is `master-games.vue`). On each page:

1. **Every request is caught.** A failure shows the server's message (`getApiErrorMessage`) in a
   `b-alert`, at the top of a modal; a load that fails shows the alert in place of the spinner. Step 7's
   `useRequest` covers most of them. Still not caught: `leagueTable` (archive, unfollow), `siteCounts`,
   `about` (donors), `leagueHistory` (delete message), `interLeagueStore.refreshBasicData`.
2. **Errors clear** at the start of each request (`useRequest` does this), and when a modal opens
   (`reset()` on `@show`, step 7's conventions).
3. **Errors follow step 7's alert convention:** a `b-alert` for a message that appears because something
   happened, a plain alert div for fixed copy. Still raw `alert-danger` divs:
   - `tradeSummary`'s `submit.errorInfo`;
   - the result errors lists, under an "Error!" heading, in `bidCounterPickForm`, `currentBidsForm`,
     `dropGameForm`, `superDropGameForm`, `gameQueueForm` and `playerDraftCounterPickForm`;
   - the store load errors (`hasError`) on `league`, `conference` and `conferenceHistory`, and
     `publisher`'s move error.

   And the other way round: the `b-alert`s of fixed copy that should become divs.
4. **A button is disabled while its request runs**, so a double click can't send twice. Done for every
   component on `useRequest` (the last of them on 2026-11-30, see the log). Still to do: `leagueTable` and
   `leagueHistory`, which aren't on `useRequest` yet, and the Enable Royale links on `league` and
   `conference`, which can't be disabled until item 13 makes them buttons. A modal that closes on OK
   doesn't need it: the draft control modals (pause, reset, undo, skip), Start Draft, and Royale
   Publisher's Sell and Set Budget. Nor does a dismissible `b-alert`, which goes on the first click.
5. **A response for an old selection is ignored** (the "Not scheduled" race in the first pass's log).
   Done in step 7 for the five pages that had it, and the game search forms; check any other load
   that follows a selection.
6. **Changing a selection clears what belonged to the old one** and goes back to page 1, so the old
   data doesn't show under the new heading (`criticsRoyale`, `royaleGroupQuarter`). Check every year,
   quarter and league selector.
7. **"Nothing found" waits** for a load that succeeded, not an empty list during or after a failed one.
8. **A button is disabled until its request can succeed:** required choices made (several used to
   throw a `TypeError`), names and messages not only spaces, sent trimmed.
9. **A modal reads its starting values when it opens** (`@show`), not when the page loads, and closing
   clears its choices. Choosing another game or publisher clears what depended on the old one (results,
   override boxes, the chosen game).
10. **vee-validate:** one statement of the rules. Only 5 of the 13 files have a `ValidationForm`; the
    other 8 show vee-validate's messages but decide whether to submit with their own checks
    (`leagueYearIsValid`, `canPlaceBid`). Wrap them in a `ValidationForm` and disable submit on its
    `meta.valid`, unless a rule can't be expressed there. Call `resetForm()` after a successful submit.
11. **Every control has a label.** Still without one: the confirmation boxes in `removePublisherModal`,
    `reassignPublisherModal`, `resetDraftModal`, `skipCurrentDraftPickModal` and `adminConsole` (their
    instruction is an alert above them); the year selectors on `league`, `conference`, `masterGames` and
    `publicLeagues`, and `masterGames`' league selector; the auto draft selects; `proposeTradeForm`'s game
    selects; `bidCounterPickForm`'s select; `gameQueueForm`'s notes; `specialAuctionsModal`'s end time;
    `royaleGroupInviteLinksModal`'s link boxes. A `toggleSwitch` is named by its state ("On", "Sort
    Mode"), not by the label beside it ("Show Projections", "Cover Art Mode").
12. **`<label>` only labels a control.** Used for prose or headings in `howToPlay`, `home`,
    `editDraftOrderForm`, `invitePlayerForm`, `conference/invitePlayers`, `royaleGroupInviteLinksModal`,
    `criticsRoyaleInfo`, `masterGameDetails`, `leagueGameSummary`, `publisher`, `topBidsAndDrops`,
    `league` ("Followers:"), `manageDrafts` ("New Special Slots"), the "Selected Game" lines in the
    override and associate modals, and the "Drag and drop" hints.
13. **Anything clickable is a button or a link.** Still not: `leagueActions`' 50 `<li v-b-modal
    class="fake-link">` items, `masterGameCreator`'s "(Settings)", the `href="#"` Enable Royale links
    on `league` and `conference`, and the copy-ID icons on those two pages. The copy icons sit inside the
    `<h1>`, so a named button there would join the heading's name ("UI League Copy League ID"), which the UI
    tests find pages by; the button has to move out of the heading.
14. **Ids are unique on the page.** A hidden `b-modal` still renders its content, so the League page's
    modals share `publisherName` (create publisher, and for a user), `newPublisherName` (change name, and
    the manager's edit) and `draftUnlistedGame` (player and manager draft). A label or `aria-describedby`
    points at the first one in the page, which may be in another modal. Use `useId()` where a component
    can appear more than once, as `possibleMasterGamesTable` and `gameSearchBox` do. (`searchGameName`,
    ten times, went with `gameSearchBox` in step 7.)

### Phase B: foundations

#### 4. Visual safety net

**Done** 2026-11-28 (e29c7f9a3).

The screenshot scripts from the first pass lived in session scratchpads and are gone. Commit a tool that
captures every page at 1600, 800 and 375px and diffs two runs, so "no visual change" can be checked
rather than eyeballed. Add an accessibility scan (axe) to the UI suite to measure goal 3.

Decided:

- **One run compares two client builds.** `scripts/Compare-Screenshots.ps1` builds the client at a base
  ref (`HEAD` by default) in a temporary git worktree, builds the working tree as usual, and runs the
  `Screenshots` tests. They start two copies of Web on the same database, one serving each build, and
  capture every item from both, one straight after the other. Data, clocks and Chrome are the same, so
  only the client differs. Two runs taken minutes apart would drift: the UI tests never delete their
  leagues, and counts and "x days ago" move.
- **It lives in UiTests**, as `[Explicit]` tests in the `Screenshots` category, so the normal suite skips
  them and they reuse its fixtures, sign-in-as and problem checks. The two packages it adds,
  `SkiaSharp` (the pixel compare) and `Deque.AxeCore.Playwright`, are UiTests' alone.
- **Steady pages.** The browser's clock is fixed at one instant for every page, both servers' clocks
  start at that instant, animations are off, and a capture waits for the network to go quiet, spinners to
  go and fonts to load. Requests to other hosts are refused, so cover art and the Google Fonts link never
  load on either side (Roboto doesn't show on Windows anyway, see step 10).
- **What's captured:** every route at 1600, 800 and 375px, full page, each width loaded fresh (a few
  tables read `window.innerWidth` when they're built). The League page as its manager (a Plus user)
  before, during and after the draft, and as a player after it; the Conference page as its manager;
  the royale pages; the request pages; the admin pages as the local admin.
- **Every modal on those pages**, at the three widths, as its own image. A modal is found through the
  `aria-controls` that `v-b-modal` sets on whatever opens it, so a list item, a button or a dropdown
  item all count, and a new modal is captured without being added to a list. A modal is named by its
  id, with any GUID taken out.
- **The report** (`TestResults/screenshots/report.html`): every capture that changed, most changed pixels
  first, with base, working tree and the changed pixels in red; then what exists on only one side; then
  how many were the same. The compare is exact. A change of size counts as a change.
- **The axe scan** runs on the working tree's side, on every page and modal at 1600 and 375px, with
  axe's WCAG 2.1 A and AA rules. This step measures and doesn't fail anything: it writes
  `TestResults/screenshots/axe.md` (violations by rule, then by page), and the baseline goes below.
  Colour contrast is counted separately, since fixing it means new colours. In step 11 each page
  family's scan becomes an assertion.

As built:

- **48 items, 426 captures, about 7½ minutes**, plus the base's `npm ci` and build the first time it
  meets a commit. The six pages of an item (three widths, two sides) work at once; one after another
  took twice as long. `-Filter "FullyQualifiedName~league"` narrows it to the pages a change touches.
- **Getting to zero differences.** Against HEAD the first full run had 3 changed captures and 9 with
  differences of a shade or two. Each cause, and what fixed it:
  - The Admin Console shows Web's database round trip and when each copy started: masked.
  - A footer logo failed to load once under the parallel load: a capture now waits for every image,
    and a local image that doesn't load fails it instead of showing as a difference.
  - The draft guide on Community, a JPEG drawn at a quarter of its size, came out one of two ways a few
    shades apart. The tests serve local JPEGs to the browser as PNGs (converted with SkiaSharp), which
    decode one way.
  - Bullets on long pages and the edges of letters differed by a shade between loads. Chrome now runs with
    `--disable-gpu-rasterization` and `--disable-lcd-text` (in `UiRun`, so for the whole UI suite), and
    each screenshot is retaken until two in a row match, as Playwright's own assertions do.
  - Of the last three full runs against HEAD, two had 0 changed and 0 faint. The third had 2 changed
    pixels and a few faint ones at the rounded corners of Most Desired Reviews' "Past week" button at
    800px, which the earlier runs showed too: known noise. The report keeps differences of 2 shades or
    less per channel in their own section, so noise is visible without hiding a real change (a colour
    tweak can be that small too).
- **It catches a real change.** `.form-group`'s margin at 1.25rem instead of 1rem showed in 15 captures on
  3 pages, from 1,436 to 561,103 pixels each.
- **Modals found:** 94 at each width, on 8 of the 48 items (31 on the League page as its manager, 18
  before the draft, 16 during it). A modal opened only from code (the royale Sell confirmation,
  `useConfirm()` dialogs) isn't captured.
- `UiTestBase` gained a factory parameter on `NewPageAsync` and `NewSignedInPageAsync`, a
  `PrepareContextAsync` hook and a `TraceContexts` switch (the captures don't trace). The output folder's
  files are cleared, not the folder, since a browser or shell may have it open.

Axe baseline (2026-11-28), 284 scans: every page at 1600 and 375px, and every modal at both:

| Rule | Scans | Elements | Where |
|---|---|---|---|
| `image-alt` | 96 | 342 | The navbar and footer on every page: the logo, Royale and Plus icons |
| `link-name` | 96 | 192 | The navbar brand and the icon-only Patreon and Discord links, every page |
| `select-name` | 26 | 38 | Year selects (League, Conference, Master Games), auto draft selects, the counter pick bid select |
| `label` | 6 | 16 | Edit League's drop limits, Reset Draft's confirmation box, the Master Game Editor |
| `link-in-text-block` | 6 | 6 | Links told apart only by colour: royale pages, Welcome |
| `aria-allowed-attr`, `aria-required-parent` | 5 each | 160 each | The accordions on FAQ, Discord Bot and Welcome |
| `scrollable-region-focusable` | 3 | 3 | `table-responsive` wrappers on the Admin Console, Support Tickets and My Current Bids |
| `list` | 2 | 2 | The logged-out navbar's `ul` |
| `color-contrast` (counted apart) | 151 | about 1,000 | Most pages; the count moves a little between runs |

The two navbar rules are most of the total, so the app shell's family in step 11 clears them for every
page at once.

#### 5. Routing

**Done** 2026-11-28 (bc511a2e4).

Spike file-based routing. vue-router 5 has it built in, and it generates typed route names and params,
which covers the typed routes step 16 skipped.

Decided:

- **File-based routing**, with vue-router 5's plugin (`VueRouter()` from `vue-router/vite`). `views/` is
  now `pages/`, one file per route, and `router/routes.ts` is gone. The plugin writes
  `typed-router.d.ts`, which is committed and in `tsconfig.json`'s `include`: route names and params are
  checked wherever a `{ name }` location is written.
- **URLs are kebab-case**, and page files are named after them: `league-history.vue` is
  `/league-history/...`. A page with no params gets its URL from its file name alone.
- **Each page declares its route with `definePage`** at the top level of its `<script lang="ts">`: `name`,
  then `path`, `alias`, `meta` and `props` as needed.
  - Route names didn't change (`welcome`, `leagueHistory`, `mastergame`), so no link did.
  - A page with params sets `path` rather than using `[param]` file names.
  - The plugin lifts `definePage` out of the page. It can use imports, but nothing declared in the same
    script, which is why `parseNumberParam` lives in `router/index.ts`.
  - A props function types its argument as `RouteLocationNormalized<'leagueHistory'>`. Untyped, its
    params are the union of every route's, and none can be read.
  - Every page keeps its `export default defineComponent(...)`, even an empty one. A script holding
    only `definePage` is left with no default export, which the dev server tolerates and the production
    build doesn't.
- **Route meta** is typed in `router/routeMeta.d.ts`, where `title` is now required.
- **Lazy loading** comes with it: the generated routes import each page when it's first visited. The
  entry script is 490 KB, down from one 2 MB script.
- **Not found:** `not-found.vue` is the catch-all route. An unknown URL shows it in place, where it used
  to redirect to `/404`.
- **Old URLs still work.** A URL that lands on Not Found and whose first segment has capitals is
  redirected to its kebab-case form, if that matches a route (`utilities/kebabCasePath.ts`). The three
  old URLs that were all lowercase, `/howtoplay`, `/mastergame/...` and `/mastergameeditor/...`, have no
  word breaks to find, so they're `alias`es. Discord messages already posted link to `/mastergame/...`.
- **ESLint's `no-undef` is off** for `.vue` files. TypeScript checks undefined names, and ESLint doesn't
  know the `definePage` global.
- **Layouts per route** are left to step 6. Route meta can carry one.

#### 6. Page layout in App.vue

**Done** 2026-11-28 (ba8db43f5, 32e636303).

The page column moves from each view to `App.vue`. Merging the `md-10` and `lg-10` versions changes the
width between 768 and 991px; log it. (The first draft gave Welcome and Admin Console an opt-out; Decided
dropped it.)

Decided:

- **One layout, no opt-out.** Every page sits in `col-md-10 offset-md-1`, the column 38 pages already use.
  No route meta or layout yet. If a page turns out to need one, it's added then. Welcome and Admin Console
  are in the same column as everything else, to see how they look.
- **Pages lose their wrapper**, and any `<div>` left doing nothing around it: a page's template can have
  several roots. Welcome's `lg-10` blocks and its FAQ's `col-10 offset-1` were page columns of their own,
  and `siteCounts` had one inside it; they go too. The `lg-10` blocks nested inside a page's column (How to
  Play, the request pages, the master game creator and editor) are page layout, left for step 11.
- **Two commits.** The first moves the column and keeps the padding as it was: `main.col-12` with the
  column inside it, two half gutters on each side. Only the pages that didn't use the `md-10` column change.
  The second makes `main` the column, in the `.row`, as Bootstrap 5 lays it out: content gains a half
  gutter (15px) on each side at every width.

As built (first commit):

- 40 pages lost their wrapper, and About, Home and Welcome the bare `<div>` around it. Publisher's wrapper
  carried a `v-if`, so it's a `<template v-if>`. App.vue lost `#top-nav-bar` and an unstyled `<div>`
  around the container and footer; nothing used either.
- Welcome's features band was a column with a background, padded by its column. It's a `row` with a
  `col-12` inside, which pads it the same way without CSS of its own. `siteCounts` is one `row` of four
  columns.
- The screenshot compare against HEAD changed 14 captures: Admin Console and Welcome at all widths they
  were captured at, Master Games at 800px, and About. Home's alert needs an unconfirmed user and
  Publisher's a failed load, so neither is captured. Two to four other short pages differ by 29 pixels in
  the eyes of the footer's Discord logo, changing from run to run: noise, since the footer didn't change.

As built (second commit):

- `container-fluid > row > main.col-md-10.offset-md-1`, with the router view straight inside `main`.
- Every page capture changed (144). 23 modal captures did too, by 4 to 1,399 pixels: the page shows
  through the edge of a modal, and the page moved under it.

#### 7. Shared components and composables

**Done** 2026-11-29 (4051957df to a70508299).

Survey the duplication first, then build what's worth it, with tests. Likely candidates:

- An error alert (the 85 `errorInfo` alerts), and one convention for raw alerts vs `b-alert`.
- A loading state.
- A request composable: busy, error through `getApiErrorMessage`, and ignoring a response that's no
  longer the latest. That fixes the "Not scheduled" race in the first pass's log.
- The game search that the bid, draft, claim and associate forms each repeat.
- A modal form shell: clear on open and close, disable while busy, show the error.
- The `text-well` section.

Building them here doesn't adopt them everywhere; the page pass does that.

A new one goes in `components/generic/` if it knows nothing about Fantasy Critic (`loadingSpinner`), or
in `components/shared/` if it does (`gameSearchBox`, which says "Game Name").

Surveyed 2026-11-28. `useRequest`, the alert convention and the spinner are done (2026-11-29); the search
box is built but nothing uses it yet.

**Done: a request composable, `useRequest`** (`composables/useRequest.ts`, written by Steve, tested in
`tests/composables/useRequest.test.ts`).

- Before: 68 components kept their own `isBusy` and 89 their own `errorInfo`, 94 wrapped a client call in
  the same try, catch and finally, and the four big game search forms each kept a `latestSearchID`.
- It returns `reactive({ isBusy, errorInfo, makeRequest, reset })`, so `submit: useRequest()` from
  `setup()` reads as `this.submit.isBusy` and `submit.errorInfo`. `makeRequest(request, fallback)` clears
  the error, sets busy, and returns `{ ok: true, value }` or `{ ok: false }` (failed, or overtaken).
  An API failure sets `errorInfo` from `getApiErrorMessage`; anything else is rethrown, even for an
  overtaken request. Only the latest request counts: an older response changes nothing, its busy and
  error included. `reset()` drops what's in flight and clears the error.
- Adopted everywhere it fits, in the commits from 4051957df to 2fb1fa885 (the last updates
  `RoyaleTests` for the purchase modal now staying open). The full UI suite passed 193 of 195 on
  2026-11-29; both failures passed on a re-run, one being that royale test and the other a one-off SignalR
  disconnect on `Capture(league-drafting-manager)`.

Conventions settled while adopting it, for the page pass and anything new:

- **Name a request for what it does**, short: `load`, `search`, `submit`, `cancel`. Never a method's name,
  since setup's returns and methods share `this`.
- **One request per independent concern.** Actions of the same kind share one (set and reset an
  override; create, edit and delete; the admin console's jobs), so they share one alert and one busy
  state. A load, a search and a submit are separate: one mustn't overtake another. Where two requests
  guard the same buttons, an `anyIsBusy` computed earns its place once it's used in two or more places.
- **Assign state only after `result.ok`**, so an overtaken response can't overwrite newer data. Use
  `if (!result.ok) return;`, or `if (result.ok) { ... }` when success is the only path that does
  anything. Steve rejected a `makeSimpleRequest` returning `T | null`: it assigns on every response and
  can't tell failure from a null value.
- **Reset only where the component starts afresh**: a modal's `@show` (clearing its form there too, not
  on `@hidden`, so closing a modal mid-request still lets a late success refresh the page),
  `initializePage` on a route change, or a successful action that sends the form back to its start. Never
  at the start of a search or on a selection change, where it could drop a request still in flight. A
  `reset()` just before the matching `makeRequest` is harmless but unneeded.
- **A refresh after an action goes through the load request**, so a failed refresh shows the load's error
  rather than going uncaught. `notifyAction` and store refreshes run after the ok check, outside the
  request.
- **A result with its own errors list** (bids, drafts, claims, drops): clear it before the request, set it
  only when `success` is false. Keep it up instead while one of its override checkboxes is ticked, so
  the box being ticked doesn't disappear during the retry.
- **A page with one banner for "the last thing you did"** (the admin pages) sets its label after
  `result.ok`, keeps a quiet initial load out of the "processing" banner, and gives an independent load
  its own request and alert.

Left as they are, for Steve:

- **The draft control modals** (pause, reset, skip, undo) close on OK before their request finishes, so
  their errors are toasts. Showing an alert would mean keeping them open until the request finishes.
- **`royaleGroup`'s load** shows "Group not found" for any failure, a 500 included. With `useRequest`, an
  overtaken response would show it too.
- **Loads through a Pinia store** (`leagueStore.initializeLeaguePage`, the conference store) and the
  deliberately silent calls (`criticsRoyale`'s group lookups, the League and Conference pages' royale
  group fetch) are outside it.

Step 3's checklist items 1, 2 and 5 are done for every component converted, and most of item 3's
`errorInfo` divs are `b-alert`s now. Item 4 wasn't at first: 11 converted components had `isBusy` but
didn't disable their buttons with it, and were fixed on 2026-11-30. What's left of items 1, 3 and 4 is
listed in the checklist.

**Done: alerts, one convention, no component.**

- 82 `b-alert`s are the same line, `<b-alert v-if="errorInfo" variant="danger" :model-value="true">`.
  A component would save the variant and the `model-value`, and add a layer.
- `b-alert` for a message that appears because something happened: an error, a result, anything
  dismissible. It renders `role="alert"`, so a screen reader announces it. A plain
  `<div class="alert alert-info">` for copy that's always part of the page, which shouldn't be
  announced. Today there are 187 raw alert divs in 74 files (38 of them danger, mostly errors, which
  become `b-alert`s) and about 13 `b-alert`s of fixed copy (which become divs).
- This replaces checklist item 3's "shared alert". Every converted component's errors follow it. One
  deliberate exception: `masterGameYearStats` keeps its small warning-style div with `role="alert"`.
- Still to do in the page pass: the fixed-copy `b-alert`s that should become divs, checked per page.

**Done: a loading spinner, `loadingSpinner.vue`.**

- 17 copies of the `circle-notch` icon as a loading spinner: 11 at 5x in the accent colour, 5 black ones
  in the bid, watchlist, draft and counter pick modals, and a 3x one on Home's Top Bids widget. Manage
  Drafts had a `b-spinner` instead. Each had its own scoped rule (some centred with flex, some with a
  top margin, two draft modals not centred at all). Nothing told a screen reader that anything was
  loading. The small spinning icons in `recentJobsTable` and `serviceMonitor` show a job's or service's
  state, so they stay.
- One component with no props: the icon at 5x in the accent colour, centred, with `role="status"` and a
  visually hidden "Loading". The caller keeps its `v-if` or `v-show`, and gives it any margin with a
  class (`royale-history`'s 50px, the modals' 20px, Manage Drafts' `mt-4`).
- Adopted everywhere in two commits: the 11 that already looked like it, then the 7 that change, logged
  below. The global `.game-list-spinner` rule had one user and went with it.
- Whether it becomes Bootstrap 5's `b-spinner` is step 10's question, and then it's one file.

**Built: a game search box, `gameSearchBox.vue`.**

- Ten forms repeat the same label, input and Search Game button. On the League page that's
  `id="searchGameName"` ten times (checklist item 14).
- Only `gameQueueForm`'s `<form @submit.prevent="searchGame">` holds just the search. In the other nine
  it also holds the slot badges, the results and, on the draft forms, the unlisted game box. None of these
  forms has a submit button, and without one a browser submits on Enter only when the form has a single
  text box. So Enter searches even with the box empty, though the button is disabled then; and on the
  draft forms, once the unlisted game box shows, Enter does nothing in either box. Five of the ten disable
  the button while the search runs; five don't.
- One component that is its own `<form role="search">`: `v-model` for the name, a `busy` prop, and a
  submit button that's disabled while busy or for a blank name. Submitting emits `search`, with nothing:
  the caller reads the name from its own `v-model` data. The name isn't trimmed before it's sent; the
  server's fuzzy match barely notices spaces. Its id comes from `useId()`. It keeps the 15px margin below
  that nine callers give `game-search-input`, and drops the `input-group-btn` wrapper, ahead of step 8.
- Forms can't nest, so adopting it means each caller's wrapping form goes in the same change. Royale's
  name is `string | null` and its search takes an argument, so it changes a little more than the rest.
- Adopted first in `playerDraftGameForm`, for review: its form wrapped the whole modal, the Draft Game
  button included. The form is gone, and the box's `search` event calls `searchGame` as the form's submit
  did. `DraftingTests` finds the box by its label.
- Then in the other nine. Each search form is gone; Bid's carried a `v-if`, which moved to a `<template>`.
  Claim and Associate already had a form of their own for the action, which stays. Royale's name is a
  string now, `''` when empty; its call already sent `null` for an empty name. The box's `busy` is the
  caller's search request, or `anyIsBusy` where the caller had one. The UI tests find the box by its
  exact label ("Game Name", not Claim's "Custom Game Name").
- No `input-group-btn` wrapper is left in any template, so its override in `bootstrap-overrides.scss`
  can go in step 8.

**The rest of the game search: left for the page pass.** Bid, Watchlist, Manager Draft and Player Draft
repeat more than the box: the Top Available and Watchlist buttons, the slot badges, the spinner, the
results heading and table, "No games were found", and an identical `fetchGames`. They differ in which
sources they offer (public bids, another publisher's watchlist, the publisher a manager drafts for), what
choosing a game does (Watchlist adds it at once), and the unlisted game on the draft forms. Only those
four use it, and its shape depends on their differences, so it's built when the League page family
reworks them. `fetchGames` is already on `useRequest` in all four (a `search` request in place of
`latestSearchID`).

**No modal form shell.** With `useRequest`, what a shell would do is call `reset()` on `@show` and put
the error alert first. Wrapping `b-modal` would mean passing its id, title, size,
footer and slots through a layer of ours for that. Checklist items 2 and 9 say what each modal does
instead.

**No `text-well` component.** It's one class of three properties, used 59 times. It moves to SCSS in step
9, and where a well is a section with a heading, step 11 makes it a `<section class="text-well">`.

Tests: Vitest for `useRequest` (busy, the error and its fallback, a non-API error rethrown, an overtaken
response, `reset()`), `loadingSpinner` (its status and text) and `gameSearchBox` (the label, an id per
box, the typed name, searching on submit, disabled and not searching while busy or blank).

**Step 7 is done** (2026-11-29). Checked after the search box was adopted:

- The Draft, PostDraft and Royale UI tests, the ones that search for games, passed (32 of 32).
- The screenshot compare against f41e9e3ff, the commit before any adoption, changed 51 captures: every
  modal with a search box, at every width, by the same 36 pixels, the button's left edge now on the
  input's border. The other 4 were the footer's Discord Bot icon, which differs by 29 pixels from run
  to run (step 6). Watchlist's box gained no gap: its 15px bottom margin collapses into the 16px of the
  `form-group` around it. The axe totals match the baseline.
- The player draft modal isn't among the captures, so it's covered by `DraftingTests` only.

**Then: component folders** (2026-11-29, 08a738791 to 3937dd816). `components/` was split into
`generic/`, `shared/` and a folder per page group, as in Decisions; the plan is
`docs/client-components-folders-plan.md`. The screenshots didn't change.

### Phase C: global CSS

Steve handed this phase over on 2026-11-30: it runs from step 8 to the end of step 10 without stopping for
review. Before any decision he might want a say in, the work so far is committed, so he can step back from
there.

Decided for the whole phase:

- **The move comes first.** Turning the plain CSS into SCSS and fixing the stylesheet order is the change
  that can alter which rule wins, so it's done first, as a move with no visible change. The overrides then
  come out against the final cascade. That's why step 8 now starts with what used to be step 9's move.
- **Square buttons stay**: they're the site's look, not Bootstrap 4's. Where a button is bigger than it
  needs to be and makes a table row or a section taller, it can be smaller, case by case, as long as it
  stays easy to hit and to read.
- **Bootstrap 5.3's dark colour mode.** The site is dark, made out of light Bootstrap one override at a time
  (table text, card text, `hr`, the body). `data-bs-theme="dark"` does that natively. Tried as a group in
  step 10.
- **Container widths and breakpoints go back to Bootstrap 5's**, which run from phones to wide monitors.
  The 1550px `xl` was set for an ultrawide monitor.
- **Scoped styles** (2,827 lines in 116 components) change only when a global change makes them redundant,
  or when one global rule clearly replaces a bunch of them. The rest is the page pass's.
- **Invisible and visible changes are separate commits**, and every visible change goes in the log.

Inventory (2026-11-30): `bootstrap-overrides.scss` 323 lines, `custom-bootstrap.scss` 83, `site.css` 284,
`footer.css` 29, `modal.css` 43. In templates: `.form-group` 196 uses in 69 files, `plain-check` 37 in 10,
`form-row` 6 in 3, selects styled with `form-control` 4, about 113 column classes in 41 files with a `.row`,
many outside one. `input-group-btn` has no uses left. `vue-multiselect` is gone (Steve's
`components/generic/multiselect.vue` wraps bootstrap-vue-next's `BAutocomplete`), so its styling isn't a
job any more.

#### 8. One stylesheet, then remove the Bootstrap 4 overrides

1. **Capture the screenshots' blind spots** first, so an override that changes them shows: the player draft
   modal, modals opened only from code (the royale Sell confirmation, `useConfirm()` dialogs), Home's alert
   for an unconfirmed email, and Publisher's load error.
2. **One stylesheet.** `site.css`, `footer.css` and `modal.css` move into `scss/`, and one entry imports
   everything in a fixed order: Bootstrap, bootstrap-vue-next, our overrides, then the site's own styles.
   Today `bootstrap-vue-next.css` loads last, because `main.ts` imports it after `App`. No visible change.
3. **The overrides, one at a time**: fix the markup that needs it across the app, delete the rule, check the
   screenshots don't move. For example `.form-group` → `mb-3`, `form-row` → `row g-2`, columns put inside
   rows, flex `.row`s replaced with `d-flex`.

**Done** 2026-11-30 (150fd69ca to a862acbc8).

As built:

- **Blind spots** (150fd69ca): `league-drafting-next-player` (signed in as whoever drafts next, so the player
  draft modal is found), `home-unconfirmed-email`, `publisher-not-found` (a publisher id that doesn't exist),
  and a new `CodeOpenedDialog` list per item for modals opened from code: the Admin Console's `useConfirm()`
  dialog and Grant Super Drops, Royale Publisher's Set Advertising Budget. The page is loaded afresh before each,
  since finding the other modals opens and closes every menu. Still not captured: modals opened from inside
  another modal (cancel a bid or drop, edit a watchlist note) and the draft-complete modal.
- **One stylesheet** (60eb39c82): `scss/main.scss` loads Bootstrap (`_custom-bootstrap`), bootstrap-vue-next's
  CSS, `_bootstrap-overrides`, `_site`, `_footer` and `_modal`, and `main.ts` imports it first. Sass loads
  the bootstrap-vue-next CSS file by its full name (`@use '.../bootstrap-vue-next.css'`); without `.css`
  the package's exports refuse it. bootstrap-vue-next's SCSS source isn't usable: it `@import`s Bootstrap's
  default variables, not ours. No capture changed.
- **Labels and form groups** (9663b934d, 5adbd5aff): 132 `control-label`s (Bootstrap 3's name) and 72 bare
  labels are `form-label`; 172 `.form-group`s are `mb-3`, except where a scoped class sets its own margin.
  bootstrap-vue-next's form text is a `div` by default (`BFormText` in App.vue's defaults), so it stays a block
  without the `.form-text` rule.
- **Rows and columns** (a18d200bb): the two global rules are gone. Rows holding no columns are plain blocks,
  Bootstrap 3 offset columns are gone, and the three columns at a page's root (How to Play, Master Game
  Request, Master Game Change Request) are in rows. Every column loses Bootstrap 4's `position: relative`;
  Public Leagues' year selector was the only thing positioned against it.
- **`form-row`** (36f2b6c83) is `row gx-2`.
- **Bootstrap 4 utility classes** (89b952b15): 60 `ml-*`, `mr-*`, `text-right`, `badge-*` and `text-muted`
  classes, which did nothing under Bootstrap 5, have Bootstrap 5's names.
- **Dropdowns** (a862acbc8): each non-navbar `b-dropdown` has `class="btn-group"` in place of the global
  `@extend`.

Kept, each with a comment saying what depends on it:

- `.table-responsive { width: 100% }`. A responsive table's wrapper scrolls, so beside a float (Current
  Bids' checkbox, the royale group standings' quarter picker) it narrows to the space left.
- `.form-select { display: inline-block }`. A select beside its label (Master Games' league), and selects
  followed by `<br>`s, which each add a line under a block (the manager transfer modals). It can go with
  the `<br>`s in step 11.
- `.input-group-sm > .form-select` heights: bootstrap-vue-next renders `input-group-sm` from `size="sm"`, so a
  search of the templates doesn't find it. It counters the site's 40px selects, and goes with them.

Gotchas:

- The UI tests check at start-up that the client build is newer than every source file, so the working tree
  can't change between a compare's build and its first capture.
- bootstrap-vue-next 1.2.3 gives `b-dropdown-item-button` `role="menu"`, not `menuitem`, so the item has no
  accessible name. Screen readers announce a nameless menu. Logged below.

#### 9. Site CSS cleanup

Rules that are dead, or that Bootstrap already has, go: `.lg-screen-minimum` → `d-none d-lg-block`,
`.text-bold` → `fw-bold`, `.text-black` (Bootstrap 5.3 has it), and the rules for packages that are gone
(`.toasted`, `.datepicker__title`, `.custom-select`, `.sr-only`). Where Bootstrap has a variable for what a
rule does, the variable replaces the rule (`$btn-border-radius: 0`, the modal's colours). `text-well`
(59 uses) stays a class, in SCSS (from step 7).

**Done** 2026-11-30 (52db23c52). No capture changed.

- Dead rules went: `v-cloak`, `toasted`, `datepicker__title`, `fb-icon`, `fake-button`, `unbulleted-list`,
  `toast-body`, `critic-royale-nav`, `custom-select`, the `sr-only` fix, the `*-screen-minimum` classes and
  `html`'s stray widths.
- Bootstrap's classes replaced the site's copies: `d-none d-lg-table-cell` and `d-none d-md-table-cell` for
  the screen-minimum classes (every use was a table cell), `fw-bold` for `text-bold`, `w-100` for
  `modal-submit-button`. Bootstrap 5.3 has `text-black`.
- Variables replaced rules for the white `hr`, square borderless alerts and selects, and borderless square
  modals. `.modal-backdrop { opacity: 0.6 }` never applied (Bootstrap's `.modal-backdrop.show` outranks it),
  so it went rather than becoming a variable.
- Buttons stay a rule: it styles `a`, `input` and `button` buttons but not the `label` buttons of a radio
  group, which Bootstrap's variables would reach too. Step 10 decides their size.

#### 10. Bootstrap 5 defaults

The visible part. Return `custom-bootstrap.scss`'s Bootstrap 4 values to Bootstrap 5's defaults a group
at a time: dark colour mode, container widths and breakpoints, gutters, font stack and RFS, card and alert
padding, border radii, form controls, table padding, sort icons, badges, button sizes. Each group gets
before and after screenshots, and is kept or reverted.

The font stack group includes `index.html`'s Google Fonts link to Roboto. Roboto is fourth in the stack,
so the download only shows where Apple's and Segoe UI aren't installed and Roboto isn't either (mostly
Linux desktops).

Also carried here: whether `loadingSpinner` becomes Bootstrap 5's `b-spinner` (from step 7; it's one
file).

**Done** 2026-11-30 (51edfd4a4 to eb2f15c3c), in five groups, each compared against the commit before it.

- **Dark colour mode** (51edfd4a4). `data-bs-theme="dark"` is on App.vue's `#vue-app`, not `<html>`:
  bootstrap-vue-next renders modals in `<body>`, so they stay light without fighting Bootstrap's
  `[data-bs-theme=dark] .x` rules inside them. `html` has `color-scheme: dark` for the scrollbars, `.modal`
  `light`. *Revised after review:* modals and popovers are dark too, so `data-bs-theme` moved to `<html>` in
  index.html, the modal body takes dark mode's background, and the `text-black` headings and black popover
  text are gone. Links keep the brand orange (`$link-color-dark`). The Bootstrap 4 colours that didn't follow the
  mode had to go with it (input text and border, select arrow, check, dropdown, popover and card borders):
  `$input-color: #495057` would have put dark grey text in dark inputs.
- **Grid and type** (2f4faca8c): Bootstrap 5's breakpoints (`xl` 1200px, `xxl` 1400px) and container widths,
  1.5rem gutters, responsive font sizes, smooth scrolling, the system font stack. The Roboto link is gone; it
  only ever showed where Segoe UI and Apple's fonts aren't installed.
- **Buttons and form controls** (e4b713b25): buttons stay square, through `$btn-border-radius: 0`, but lose
  the 40px minimum height. That was the "big button" Steve noticed: a small button was 40px too, and
  set the height of every table row it sat in. Selects match inputs (38px, bordered, rounded); `plain-check` is
  `form-check`.
- **Tables and the rest** (eb2f15c3c): table, badge, card, alert, dropdown and popover padding, the 1px header
  line, bootstrap-vue-next's own sort arrows, 2rem list indents, dark mode's pagination.
- **Kept, deliberately:** solid-colour alerts and table row variants with white text (Bootstrap 5's pale tints
  look washed out on a black page); white text on info and warning buttons; the site's table colours
  (Bootstrap's dark-mode table is all but the same, and the sticky-column rules need solid colours);
  uppercase bold buttons; `loadingSpinner` (the brand's accent-coloured spinner, already accessible).

What's left in `_bootstrap-overrides.scss` is the site's own look (solid alerts and row variants, white button
text, the sticky-column colours, the bg-primary header row), three rules with a named dependent (above,
step 8), and two fixes (the navbar toggler's mouse focus ring, bootstrap-vue-next's hidden sort text widening
a phone page). It went from 323 lines to 123, and the global styles as a whole from 762 to 402.

Checked after the last group:

- **Accessibility didn't suffer.** The axe scan of the client from before phase C, on the same captures:
  958 elements outside colour contrast, 1,654 in it. After: 957 and 1,630. `scrollable-region-focusable`
  went from 3 scans to 2, and no rule got worse. Most of what's left in colour contrast is white text on the
  info-blue and orange buttons and alerts, the site's palette, which this phase kept.
- **The UI suite** passed 197 of 198. `BidTests.PlaceACounterPickBid` fails, before and after a re-run, because
  the server refuses the bid: the first game in the list "does not have a confirmed release date in 2026,
  and the 'counter pick deadline' has already passed". The calendar has caught up with the test's choice of
  game; nothing in the page changed.
- Vitest (86 tests), ESLint, Prettier and `dotnet format` on the UI tests are clean.

### Phase D: page by page

#### 11. Page families

In the first pass's order: shared leaves, app shell and static pages, master game pages, request pages,
Home, Critics Royale, league creation and settings, Publisher, league history and stats, the League page
(split as before), Conference, admin pages.

The component folders follow the same groups, so a family's pass takes in its folder and that folder's
`modals/` as well as its pages. If a pass changes which groups use a component, move the component to
match: into the group's folder once only that group uses it, or into `shared/` once a second group does.

On each page:

- Remove elements that do nothing.
- Semantic markup: `<header>`, `<nav>`, `<main>` and `<footer>` in the app shell; a `<section>` with its
  heading; heading levels in order; `<dl>` for label and value lists; `<ul>` for lists of links; buttons
  for anything clickable; margins instead of `<br>`.
- Use the step 7 components.
- Apply step 3's checklist.
- UI tests for the family, and a clean accessibility scan.

**Colour contrast, decided before the first family** (2026-11-30). Steve chose new text colours over leaving
`color-contrast` out of the assertion, so each family's clean scan includes it. Almost every failure was white text
on the brand orange (2.48:1), the info blue (2.61:1) and the warning orange (3.44:1); WCAG asks for 4.5:1.

- **Black text on primary, info and warning**: buttons, alerts, badges and warning table rows. It's what Bootstrap 5
  picks by contrast; the site had forced white back. The brand colours themselves are unchanged.
- **Active controls**: `$component-active-color` is black, for the selected pill tab, the checkbox tick, the active
  dropdown item and page number. The five copies of a scoped rule that made every pill tab white (Home, Top Bids
  and Drops, Critics Royale) are one global rule: white until selected.
- **Links on alerts** take the alert's text colour, underlined, as `.alert-link` does. The brand orange was 1.05:1 on
  the info alert and invisible on the primary one. The `text-white` and `text-secondary` classes inside alerts that
  overrode this are gone (nine modals, five FAQ links).
- **The secondary grey** (`$secondary`, `$card-bg`) is #3a3a3a, not #414141, so the brand orange on it is 4.59:1, not
  4.12:1: the League page's actions panel, the announcement links. `#a27022`, the link hover colour, is still 2.6:1 on
  it; axe doesn't test hover.
- **Modals** were added along the way: the dark modal was the same grey as the page's `text-well`s behind the backdrop,
  with no edge. They're on dark mode's `secondary-bg` (#343a40), a shade lighter, with Bootstrap's 1px translucent
  border back.

The scan after: colour contrast went from 1,658 elements to 4, all in Assign Players' drag list (the Conference
family's), which already failed. The other rules are unchanged at 957. `link-in-text-block` (6: the royale
quarter link, Welcome's OpenCritic link) is links in prose with no underline, left to their families.

**Sweeps, decided before the first family** (2026-11-30). A scan of the templates for what every family would
otherwise fix by hand. Three are done app-wide first, each its own commit:

- **`<br>`** (105 in 32 files). A pair of them as a paragraph break (about 23 pairs, in alerts, popovers and modal
  text) becomes a `<p>` per paragraph; one per sentence in a block of prose becomes `<p>`s or flowing text; one
  for space between blocks (after a select, between FAQ cards) becomes a margin on the block above. A real line
  break in short text stays (the Welcome hero, a two-line table heading); lines that are a list become one.
  Alerts and popovers get a rule dropping their last child's bottom margin, and `.form-select`'s inline-block
  override goes with the `<br>`s after selects. `full-width-button` (100% width and a 10px top margin, mostly
  after those `<br>`s) becomes `w-100` and a margin class. Visible: a paragraph gap is 1rem, not a blank line.
- **Classes that do nothing**: `form-horizontal` (Bootstrap 3) on 29 wrapper divs, which go, and `input` on 99
  inputs. No visible change.
- **`table-responsive-sm` on a `<table>`** (14 in 10 files). Bootstrap 4 made the table itself a scrolling block;
  Bootstrap 5's class only sets `overflow-x`, which a table ignores. They get a `table-responsive` wrapper.

**Done** 2026-12-01 (be8b54d0e to ed07ff2e9), each compared against the commit before it.

- **Classes that do nothing** (be8b54d0e): 21 `form-horizontal` divs gone, the class off 8 forms, `input` off 82
  inputs, and a stray `no-footer` off `proposeTradeForm`'s form. No capture changed.
- **Responsive tables** (8d78f0c46): 13 tables in a `table-responsive` div, which takes any `v-if`/`v-else`. Six
  captures changed: Master Game Request, Master Game Change Request, both active request lists and Pending Master
  Game Updates no longer widen the page at 375px (Active Change Requests was 700px wide), and Active Change
  Requests' table at 800px scrolls inside the column instead of running past it.
- **`<br>`** (b0273ce30, ed07ff2e9): 94 of the 105 are gone.
  - Paragraph breaks are `<p>`s: the popovers on ineligible games, empty counter pick slots, failing bids, Projected
    Points and royale ineligible games; the alerts in the conference modals, the icon forms, Super Drop, Conference's
    next steps, Edit League's four, Top Bids and Drops' year choice; Discord Bot's five command notes.
  - Sentences on their own lines flow as one paragraph: the bid, counter pick bid, drop, undo and royale purchase
    intros, and Player Draft's override note.
  - Lists: the creation presets (`list-unstyled`) and FAQ's scoring examples.
  - Margins: FAQ's section headings (`mt-4`, the 24px the `<br>` made), Discord Bot's links, Welcome's second band,
    the League page's news and summary, the invite link buttons; after a select, the transfer modals' buttons (`mt-3`).
  - `.alert, .popover-body { > :last-child { margin-bottom: 0 } }` in `_site.scss`. An element is the last child
    even when bare text follows it, so five alerts with text after a list lost the list's margin; that text is a
    `<p>` now (Remove Player, Disconnect Player, the special auction warning, Publisher's ineligible slots, a
    trade's error).
  - `.form-select`'s inline-block override is gone. Master Games' league label and select are a wrapping flex row;
    Reassign League Manager's two fields are a group each. `full-width-button` (22 uses, and a scoped copy) is
    `w-100 mt-2`, or `mt-3` where it followed a select's `<br>`s.
  - Kept (11): real line breaks in short text (Welcome's hero and its three steps, the Projected Points heading, the
    two Pause Draft First notes, a removed game's note) and three inside Discord Bot's parameter paragraphs, which
    are `<p>`s nested in `<p>`s: the Discord Bot family's.
  - 185 captures changed against the commit before: every modal and page with a select moved by a few pixels, and
    the ones above by more. The axe totals are unchanged (957 elements, 4 in colour contrast). Vitest passed, and
    the UI suite passed 197 of 198: `BidTests.PlaceACounterPickBid` fails as it did after phase C, the server
    refusing the bid because the counter pick deadline has passed.

Left to the families, as conventions:

- **Modal submit buttons.** 30 modals put `<input type="submit" class="btn">` in the footer with no form around
  it, so Enter does nothing. Some of these are better as real forms; each is decided with its family.
- **`<hr>`** (113) stays only as a break between topics, never for spacing; decided with the page's sections.
- **Heading levels in modals**: the title is an `h5`, but bodies start at `h1`, `h3` or `h4`.
- **Table defaults** stay on each `b-table`: putting `bordered striped responsive` in App.vue's defaults would
  need opt-outs on about 13 of the 53.
- Welcome's step icons have `:style="{ color: 'd6993a' }"`, with no `#`, so they were never orange.

Carried forward from earlier steps, for the family named:

- **Master game pages:** How to Play, the request pages and the master game creator and editor nest `lg-10`
  blocks inside the page column (step 6).
- **League page:** the rest of the game search that Bid, Watchlist, Manager Draft and Player Draft repeat
  (step 7).
  Add Publisher Game's Counter Pick checkbox sits below and left of its label: the label comes first, and
  both are in a `<span>` inside the `form-check` (phase C, dark modals).
  The publisher cover view's `.game-text` and the game tables' `.move-button` still have the four 2px black blurs
  the tag badges had; give them the badges' 1px outline (step 11, tag badge contrast).
- **League history and stats:** the same for the Hall of Fame cards' `.game-text` (`hallOfFameGame.vue`).
- **Every family:** the fixed-copy `b-alert`s that should become divs, and `text-well` sections with a
  heading becoming `<section class="text-well">` (step 7).
- **Every family** (phase C): floats beside a responsive table (Current Bids' checkbox, the royale group standings' quarter picker), which
  keep `.table-responsive`'s width rule; `fake-link` items (60) and `.btn`'s global 5px right margin, which
  go when those become real buttons and button groups.
- **For Steve, no step yet** (step 7's "Left as they are"): the draft control modals' errors as toasts,
  `royaleGroup`'s "Group not found" for any failure, and the loads that go through Pinia stores.

## Found along the way

Bugs found, and every deliberate change in behaviour or appearance.

| Step | Where | What | Fix |
|---|---|---|---|
| 2 | `leagueTagSelector.vue` | At phone width the tag lists sat side by side and the create and edit pages scrolled sideways (first pass, step 10) | The lists stack below `md` |
| 2 | `leagueTagSelector.vue` | From `md` up the two lists are now equal widths; each was as wide as its longest badge | Visible change |
| 2 | `leagueTagSelector.vue` | Each tag row has a Ban or Allow button, so rows are a few pixels taller; at phone width the longer badges wrap onto two lines | New control |
| 2 | `leagueTagSelector.vue` | On touch, a drag starts after a long press, so a swipe over the lists scrolls the page | Behaviour change on touch only |
| 2 | `CreateLeagueTests` | Every test failed at its start since the "Select Preset" step (2026-11-15): it waited for a "Game Settings" heading that no longer exists | `StartAsync` presses Select Preset |
| 2 | `leagueYearSettings.vue` | The drop limits table's `table-small` isn't a class, so the table kept full padding and was 341px wide in a 275px column at phone width | `table-sm`: smaller cell padding at every width |
| 3 | `createRoyalePublisherForm.vue`, `royaleChangePublisherNameForm.vue` | A name of only spaces enabled the button, and the server answered "You cannot have a blank name." The rename also sent the name untrimmed | The button is disabled for a blank name; both send it trimmed |
| 3 | `managerEditPublishersForm.vue` | A manager could save a publisher's name as empty or spaces; the server accepts it | Edit Publisher is disabled for a blank name; the name is sent trimmed |
| 3 | `views/manageDrafts.vue` | A draft could be added with a name of only spaces, or saved from Edit with an empty one; the server accepts both | Add Draft and Save are disabled for a blank name; the name is sent trimmed |
| 3 | `bidCounterPickForm.vue`, `currentBidsForm.vue` | Their Bid Amount labels pointed at `bidGameForm`'s box, which comes first on the League page, so clicking the label focused nothing visible | Each modal's box has its own id |
| 3 | `bidGameForm`, `bidCounterPickForm`, `currentBidsForm`, `DraftCreationSettings` | Validation messages named the field by its code name: "The bidAmount field is required", "The gamesToDraft-0 field must be 1 or more" | They say "Bid Amount", "Games to Draft" and "Counter Picks to Draft" |
| 3 | `proposeTradeForm.vue` | The remove icons were a clickable `div`, out of keyboard reach | Buttons named "Remove offered game N" and "Remove received game N". No visible change |
| 3 | `ConferenceTests.CreateAConference` | Failed at its start since the "Select Preset" step (2026-11-15), as `CreateLeagueTests` did in step 2 | Presses Select Preset |
| 3 | `BidTests.ReorderEditAndCancelBids` | Expected "Bid for X for $7 was made." after an edit, but the edit's toast says "was updated." since 0a2bd8a28 (2026-11-21) | Expects "was updated." |
| 4 | `views/masterGameRequest.vue` | At 375px the My Current Requests table makes the page 467px wide, so it scrolls sideways | Left for the page pass |
| 4 | UI suite | 19 tests fail on HEAD (bd753663d), checked with this step's changes stashed. 8 in `MasterGamesTests` and `PublicLeaguesTests`, and probably most of `GameStatsTests` and `LeagueHeaderTests`, match API URLs in lowercase (`**/api/game/...`), but the generated client calls `/api/Game/...` and Playwright's globs are case-sensitive. The rest wait for things recent page changes renamed or replaced: Change League Options' `#newleagueName`, Special Auctions' Cancel, the tag overrides' "Search or add a tag", the royale budget box, the leaderboard's canvas | Fixed after step 4, below |
| 4 | UI suite, after step 4 | A rerun on HEAD c63f58ef9 failed 11, not 19, so some come and go. The URL patterns were written for the old axios calls: lowercase controllers, and `GetRecentMasterGameChanges?mode=NewGames` where the generated client sends the enum's number (`mode=1`). The rest followed page changes: `#newLeagueName`'s capital L; Special Auctions closes after Create since `c47befc67`; the tag box is now `multiselect.vue`, whose list stays open over Set Tags until a click outside it; the tag toasts say "had its tags overridden."; the royale budget box is a spinbutton (`type="number"`); the chart now reads each publisher's `publisherGames`, which the planted top 10 lacked ("e.publisherGames is not iterable") | Every URL pattern uses the generated client's casing; the tests follow the pages |
| 5 | Every page URL | 31 of the 44 URLs changed to kebab-case (`/leagueHistory/...` is `/league-history/...`) | Old camelCase URLs redirect; `/howtoplay`, `/mastergame/...` and `/mastergameeditor/...` are aliases |
| 5 | `GameUrlBuilder.cs` | The Discord bot's game links pointed at `/mastergame/` | They point at `/master-game/` |
| 5 | `not-found.vue` | An unknown URL redirected to `/404`, and logged out, to the login page | The page shows at the URL that was asked for, signed in or not |
| 5 | `SingleGameNewsPublisherViewModel` | `LeagueID`, `Year` and `PublisherID` were nullable though always set, so typed routes refused them as link params | Non-nullable. The JSON doesn't change |
| 5 | `royale-group-quarter.vue` | The publisher link checked `hasPublisher`, so typed routes refused the optional `publisherID` | It checks `publisherID`. No visible change |
| 5 | `games.vue` | The nav links took any string as a route name | Each holds a typed location |
| 6 | `admin-console.vue` | The only page at full width | In the page column: 1/12 narrower each side from 768px up |
| 6 | `games.vue` | The only page in a `col-lg-10` column, so full width between 768 and 991px | The `md-10` column: narrower between 768 and 991px |
| 6 | `index.vue` (Welcome) | Its hero, features and "So far we have" blocks were `lg-10` columns; its other bands, the FAQ's `col-10 offset-1` and the counts ran the full width | All in the page column. Bands are as wide as the column; between 768 and 991px everything is narrower |
| 6 | `about.vue` | The statistics band ran the full width | As wide as the page column |
| 6 | `home.vue`, `publisher.vue` | The email confirmation alert (Home) and the load error (Publisher) were full width, above the column | Inside the column |
| 6 | `App.vue` | Page content had two half gutters of padding on each side: 30px from the screen's edge on a phone | `main` is the column, with one half gutter: every page's content is 15px wider on each side |
| 7 | Every loading spinner | Nothing told a screen reader that anything was loading | `loadingSpinner` has `role="status"` and a visually hidden "Loading". No visible change |
| 7 | `bidGameForm`, `gameQueueForm`, `managerDraftGameForm`, `playerDraftGameForm`, `playerDraftCounterPickForm` | The search and load spinners in these modals were black, unlike every other spinner | In the accent colour |
| 7 | `managerDraftGameForm`, `playerDraftGameForm` | The search spinner sat at the left of the modal | Centred |
| 7 | `topBidsAndDropsWidget.vue` (Home) | Its spinner was 3x, smaller than every other | 5x |
| 7 | `manage-drafts.vue` | Loading showed Bootstrap's small `b-spinner` | The site's spinner, keeping its top margin |
| 7 | `playerDraftGameForm.vue` | Enter searched with the box empty; once the unlisted game box showed, Enter in the search box did nothing; Search Game stayed enabled while a search ran | `gameSearchBox`: Enter searches whenever Search Game is enabled, which it isn't for a blank name or during a search |
| 7 | The other nine game search modals | The same Enter behaviour (on Claim and Manager Draft, Enter stopped searching once the unlisted game box showed). Bid, Watchlist, Manager Draft and Royale kept Search Game enabled during a search. On the League page the ten search boxes all had `id="searchGameName"`, so a label could point at another modal's box | `gameSearchBox` in each, with its own id |
| 7 | `royalePurchaseGameForm.vue` | Enter with the box empty listed the top games, as List Games does | Enter does nothing for a blank name; List Games still lists them |
| 7 | Every game search box | The button sat in an `input-group-btn` span, so its border sat beside the input's | The button is a direct child of the `input-group`, as in Bootstrap 5: its border overlaps the input's by 1px |
| 7 | `create-league.vue`, `create-conference.vue`, `league.vue`, `conference.vue`, `leagueYearStandings`, `tradeSummary`, `currentDropsForm`, the four royale publisher forms | Each had `useRequest` but its buttons stayed enabled while a request ran, so a double click sent twice: Create League and Create Conference created two | Create, Join, Accept, Decline, Follow, Unfollow, Rescind Invite, every trade and vote button, Cancel (drop) and the royale publisher forms' buttons are disabled while their request runs |
| 8 | `most-desired-reviews.vue` | The period buttons are labels, so the global label rule gave them an 8px bottom margin | The gap under them is the same 1rem as every other form group |
| 8 | League, Conference, Master Games and Public Leagues headers; the request lists; Action Processing Dry Run; Master Game Editor's note; Master Game's sub games; League's invite buttons | Each was in a `.row` with no columns, whose negative margins put the content 15px outside the page column on each side | Plain blocks: the content lines up with the rest of the page |
| 8 | `public-leagues.vue` | The year selector was positioned absolutely against the page column | A flex header like League's: the selector sits at the right of the heading's row |
| 8 | The request pages, Master Game Creator | Submit sat in a Bootstrap 3 offset column, 15px in from the fields above | Lines up with the fields |
| 8 | How to Play, Master Game Request, Master Game Change Request | A column outside a row was padded 15px more than the sections above it | In a row, lined up with them |
| 8 | Admin Console's job filters, Support Tickets, Site Announcements | `form-row`'s 10px gutter; at phone width the fields sat side by side, squeezed | `row gx-2`'s 8px; below 576px each field is full width, one under another |
| 8 | Admin Console, the royale pages, Manage Drafts, Master Game Change Request | Bootstrap 4's `ml-*`, `mr-*`, `text-right` and `badge-*` did nothing on this branch: buttons touched, numbers sat left, badges had no colour | Bootstrap 5's names: spaced, right-aligned and coloured as in production |
| 8 | `b-dropdown-item-button` (bootstrap-vue-next 1.2.3) | Each item button has `role="menu"` instead of `menuitem`, so a screen reader announces a menu with no name | Not fixed: it's the library's. The Admin Console's Other Jobs and the year menus use it |
| 10 | Every page | The pages were light Bootstrap painted dark one override at a time | Bootstrap 5.3's dark colour mode: inputs, selects and dropdowns on the pages are dark, table and accordion borders a softer grey, secondary text lighter. Modals stayed light at first; see the next row |
| 10 | Every modal | Inputs had Bootstrap 4's #495057 text and #ced4da border | Bootstrap 5's: text a shade darker, border a shade lighter |
| 10 | Every page | 30px gutters; `xl` started at 1550px | 1.5rem gutters (content 3px wider each side); `xl` at 1200px and `xxl` at 1400px, so `col-xl-*` layouts (How to Play's four steps) start at 1200px |
| 10 | Every page | Headings were the same size on a phone as on a desktop | Responsive font sizes: an h1 is about 28px at 375px, 40px from 1200px |
| 10 | `index.html` | Every page downloaded Roboto from Google Fonts | Gone. The stack starts with `system-ui`, which is Segoe UI on Windows, as before |
| 10 | Every button | At least 40px tall, small ones included, so a row with a small button was 40px+ | 36px, small 29px: tables with Select or Details buttons are noticeably denser |
| 10 | Selects | Borderless, square and 40px, unlike the inputs beside them | Bordered, rounded and 38px, like the inputs |
| 10 | `plain-check` checkboxes (bid, claim, draft, message forms) | The browser's own checkbox | Bootstrap's, like the b-form-checkbox ones |
| 10 | Every table | 0.75rem cell padding, a 2px header line, Bootstrap-Vue 2's double sort triangles | 0.5rem padding, a 1px line, bootstrap-vue-next's single arrow |
| 10 | Badges, cards, alerts, dropdowns, popovers, lists | Bootstrap 4's padding and the browser's 40px list indent | Bootstrap 5's: alerts and cards a little roomier, badges a little larger, lists indented 2rem |
| 10 | Pagination | `pagination-dark`'s #444 buttons | Dark mode's own pagination, with the orange active page |
| 10 | `masterGamesTable.vue` | Critic Score Link and Tags scrolled away with the rows: their `position-relative` beat bootstrap-vue-next's sticky positioning, which, unlike Bootstrap-Vue 2's, isn't `!important`. The other headings let the rows show through their top pixel | The two headings lose `position-relative`; sticky headings stick 1px higher |
| 10 | `minimalPlayerGameTable.vue` | The league page's publisher boxes and their game cells had white borders | Dark mode's border colour, as on every other table; the next-to-draft green border is unchanged |
| 10 | Every modal and popover | Light: a #d4d4d4 modal body with black text, white inputs, light pagination and near-white borders on the site's dark tables; game popovers light, others dark | Dark mode, like the pages: modals on dark mode's #212529 with light text, popovers all dark. The header and white × are unchanged |
| 11 | Every primary, info and warning button, alert, badge and warning table row | White text on them, at 2.5 to 3.4:1 | Black text. The selected pill tab, checkbox ticks and the active dropdown item and page number too |
| 11 | Links on alerts | The brand orange, or `text-secondary` grey, on the alert's colour: 1.05:1 on info, invisible on primary | The alert's text colour, underlined |
| 11 | Cards, secondary buttons and alerts | #414141: the brand orange links on it were 4.12:1 | #3a3a3a, a shade darker |
| 11 | Every modal | The same grey as the page's dark sections behind it, with no edge | #343a40, a shade lighter, with a 1px translucent border |
| 11 | The request pages, Pending Master Game Updates | Their raw tables' `table-responsive-sm` does nothing in Bootstrap 5, so at 375px the tables widened the page (to 700px on Active Change Requests) and at 800px ran past the column | They scroll inside the column at every width |
| 11 | Alerts, popovers and modal text | A blank line (`<br><br>`, 24px) between paragraphs; a paragraph or list ending an alert added 1rem to its bottom padding | `<p>`s, 1rem apart; nothing added at the end |
| 11 | Bid, counter pick bid, drop, undo and royale purchase intros; Player Draft's override note | One sentence per line | One paragraph |
| 11 | Edit League's alerts, Discord Bot's command notes, the Projected Points popover | A single `<br>` before a second point | A new paragraph, 1rem below |
| 11 | Every select | Inline-block, a few pixels taller in its line | A block, as in Bootstrap 5: what's below moves up a little |
| 11 | FAQ, Discord Bot, Welcome, League page, invite link buttons, the transfer modals | Spacing from `<br>`s | The same 24px as a margin, which collapses with a neighbour's margin, so some gaps are smaller; the transfer modals' button is 16px below the select |
| 11 | Buttons with `full-width-button` | 10px above | 8px (`mt-2`) |
