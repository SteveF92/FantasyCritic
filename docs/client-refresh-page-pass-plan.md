# Client refresh: the page pass

Step 11 of [client-refresh-plan.md](client-refresh-plan.md), Phase D: every page, family by family. It has its
own plan because it's the longest step, and because each family will settle things the later ones should
follow. Those go in [Patterns](#patterns), and every visible change goes in
[Found along the way](#found-along-the-way).

Not started (2026-12-01). The phases before it are done: the page column is in `App.vue`, `useRequest`,
`loadingSpinner` and `gameSearchBox` exist, the global CSS is Bootstrap 5's with the site's look on top, colour
contrast is settled, and the app-wide sweeps (`<br>`, dead classes, responsive tables) are done.

The notes under each family were gathered from the earlier steps and the scans before the pass started. Check
each one still holds when the family starts; some will have been fixed in passing.

## How a family goes

A family is a step: built, tested, committed and reviewed before the next. The League page is four.

Within a family, one file at a time, in the order listed below: Claude changes the file, commits it at the end of
the turn, and stops for Steve to review and discuss it before the next. Steve's own changes during review are
commits of their own, so his and Claude's stay apart; small follow-ups can be amended in. A file that needs
another first moves up the list, so the list stays the order we go in.

Each file is checked with the type-check, lint, and a look in Claude's browser at desktop and phone sizes. The
screenshot compare, the UI tests and the accessibility scan run once, to close the family (Steve, 2026-12-05): run
per file, they seldom found anything the browser check hadn't, took 5 to 10 minutes each, and went stale whenever
either of us edited during the run. Whatever they find is fixed in commits of its own before the family closes.

Within a page, its modals come last (Steve, 2026-12-04). The components that make up the page's own layout go with
the page, whenever they fit; the modals it opens wait until the page is done. Family 6 found this the better
order: the page settles first, and the modals then follow the patterns the first of them settles.

Two pairs of dev servers run through the pass. Steve's are on the usual ports (Web on 4554, Vite on 44477),
against whichever database his user secrets name. Claude's are `.claude/launch.json`'s `web-seeded` and
`client-seeded`, on 4564 and 44487 against the seeded database (`scripts/Start-SeededWeb.ps1`).

1. **Scope.** The family's pages, its component folder and that folder's `modals/`, as listed below. If the pass
   changes which groups use a component, move the component to match: into the group's folder once only that
   group uses it, or into `shared/` once a second group does.
2. **Read [Patterns](#patterns)** first, and settle any open pattern the family is the first to meet.
3. **Invisible changes and visible ones are separate commits.** Removing an element that does nothing, or a
   semantic element that looks the same, is invisible; the screenshot compare shows it.
4. **Screenshot compare**, at the end of the family, against the commit before it, filtered to its captures
   (`scripts/Compare-Screenshots.ps1 -Filter "FullyQualifiedName~league"`). It always uses the seeded database,
   whatever Web's user secrets say.
5. **Tests**, at the end of the family. UI tests for the family's flows, and the family's accessibility scan clean,
   colour contrast included. Vitest tests for any new component, composable or helper.
6. **Log** every visible change and every bug in [Found along the way](#found-along-the-way), and add anything
   settled to [Patterns](#patterns).

## On each page

- Remove elements that do nothing.
- Semantic markup: `<header>`, `<nav>`, `<main>` and `<footer>` in the app shell; a `<section>` with its heading;
  heading levels in order; `<dl>` for label and value lists; `<ul>` for lists of links; buttons for anything
  clickable; margins instead of `<br>`.
- Use the step 7 components: `useRequest`, `loadingSpinner`, `gameSearchBox`.
- Apply [the checklist](#the-checklist).
- UI tests for the family, and a clean accessibility scan.

## The checklist

From step 3's survey of the conventions the first pass settled late (2026-11-22, brought up to date 2026-11-29).
The item numbers are the ones the main plan refers to. The places each item still applies are listed under
their family.

1. **Every request is caught.** A failure shows the server's message (`getApiErrorMessage`) in a `b-alert`, at
   the top of a modal; a load that fails shows the alert in place of the spinner. `useRequest` covers most of
   them.
2. **Errors clear** at the start of each request (`useRequest` does this), and when a modal opens (`reset()` on
   `@show`).
3. **Errors follow step 7's alert convention:** a `b-alert` for a message that appears because something
   happened, a plain alert div for fixed copy. And the other way round: a `b-alert` of fixed copy becomes a
   div.
4. **A button is disabled while its request runs**, so a double click can't send twice. A modal that closes on
   OK doesn't need it (the draft control modals and Start Draft), nor
   does a dismissible `b-alert`, which goes on the first click. Done for every component on `useRequest`.
5. **A response for an old selection is ignored** (the "Not scheduled" race in the first pass's log). Done in
   step 7 for the five pages that had it and the game search forms; check any other load that follows a
   selection.
6. **Changing a selection clears what belonged to the old one** and goes back to page 1, so the old data doesn't
   show under the new heading. Check every year, quarter and league selector.
7. **"Nothing found" waits** for a load that succeeded, not an empty list during or after a failed one.
8. **A button is disabled until its request can succeed:** required choices made, names and messages not only
   spaces, sent trimmed. Several buttons used to throw a `TypeError` with a choice missing.
9. **A modal reads its starting values when it opens** (`@show`), not when the page loads, and closing clears
   its choices. Choosing another game or publisher clears what depended on the old one (results, override
   boxes, the chosen game).
10. **vee-validate: one statement of the rules.** Wrap the fields in a `ValidationForm` and disable submit on its
    `meta.valid`, unless a rule can't be expressed there. Call `resetForm()` after a successful submit. Only 5
    of the 13 files that use vee-validate have a `ValidationForm`; the other 8 decide whether to submit with
    their own checks (`leagueYearIsValid`, `canPlaceBid`).
11. **Every control has a label.**
12. **`<label>` only labels a control**, never prose or a heading.
13. **Anything clickable is a button or a link.**
14. **Ids are unique on the page.** A hidden `b-modal` still renders its content, so a label or
    `aria-describedby` can point into another modal. Use `useId()` where a component can appear more than once,
    as `possibleMasterGamesTable` and `gameSearchBox` do.

## Patterns

### Settled

- **Site text is Steve's** (2026-12-05, the About page's AI use policy). Wherever a change needs words the site
  shows, visible or not (headings, labels, buttons, table headings, alt text, `aria-label`s, hidden spans, the
  fallback message of a `makeRequest`, toasts), Claude writes `STEVEWRITES` in their place, beside any value they
  show, and lists the places at the end of the turn. Two exceptions (2026-12-05), which Claude writes itself and
  also lists: a Title Case label that only names what the page already names (the field's heading, a column the
  table shows, the plain noun for a control's values, like "Year"), never a button, link, action phrase or alt
  text; and a `makeRequest` fallback of the form "Something went wrong when ...". When in doubt, the marker.
  Steve finds them all by searching for `STEVEWRITES`. Words
  that already exist on the site may be reused or combined. Tests find such an element by its role, id or what's
  around it, never by the marker. Families 1 to 6 were swept for this on 2026-12-05.
- **Requests:** step 7's conventions in the main plan (name a request for what it does, one per independent
  concern, assign only after `result.ok`, reset only where the component starts afresh, refresh through the
  load request).
- **Alerts:** `b-alert` for a message that appears because something happened, which renders `role="alert"`
  and is announced; a plain `<div class="alert">` for fixed copy, which isn't, so it has no `role="alert"`
  either. One deliberate exception: `masterGameYearStats`' small warning div keeps `role="alert"`.
- **One request, one form** (Steve, step 7). A modal isn't one form by default: a search box is its own form
  (`gameSearchBox`), and the action is another.
- **`text-well`** stays a class. A well that is a section with a heading becomes `<section class="text-well">`.
- **`<hr>`** only as a break between topics, never for spacing.
- **A `b-alert` that comes and goes is `v-if` with `:model-value="true"`** (2026-12-04), never toggled through
  `:model-value`: bootstrap-vue-next 1.2.3's BAlert stays shown when its model-value goes false within about 150ms
  of going true, and never hides with `no-fade`. The tag warnings in `leagueTagSelector` and
  `specialGameSlotSelector` were first. Four still toggle it: `bidGameForm`'s early access warning (10d),
  `changeLeagueOptionsForm`'s Discord warning (10e), Conference History's empty message (11), and Master Game Change
  Request's OpenCritic warning (family 4, done), which typing can toggle quickly.
- **A line between boxes or sections is `.topic-break`** (Steve, 2026-12-04): on the element that starts the next
  part, it draws an `<hr>`'s line in the gap above it, from the `$hr-*` variables in `_bootstrap-overrides.scss`.
  Where the parts are elements of their own (wells, sections, a field's block), their edges already mark the break,
  so a screen reader needn't be told of a separator as well. The `<hr>` under each page's `h1` stays until
  [family 13](#13-page-headers). Create League was first.
- **Table defaults** (`bordered`, `striped`, `responsive`) stay on each `b-table`: putting them in App.vue's
  defaults would need opt-outs on about 13 of the 53.
- **Buttons are rounded now (Steve, 2026-12-05)**. A button bigger than it needs to be can be smaller, case by case, as long as it stays
  easy to hit and to read.
- **Theme colours, not hard-coded ones** (2026-12-01). The brand orange `#d6993a` is the theme's `$primary`: use
  `text-primary` or `bg-primary` in markup and `var(--bs-primary)` in CSS, so the colour lives in one place. The
  same for any other colour the theme already has. `loadingSpinner` was first; 18 `.vue` files and one rule in
  `_site.scss` still hard-code the orange.
- **No `d-*` display utilities on a component's root** (2026-12-01). They're `!important`, so they beat the
  inline `display: none` of a caller's `v-show`. Set the root's display in its scoped style.
- **An order that differs by screen size moves in the page** (2026-12-03): render the part in one place or the other
  with `useMediaQuery`, not CSS `order`, which leaves the reading and tab order as they were. Home's announcement was
  first.
- **A row's second link to the same place is hidden** (2026-12-03): an icon link beside the name link gets
  `tabindex="-1"` and `aria-hidden="true"`, so it isn't a nameless link and a second Tab stop; a click still works.
  Home's league, invite and conference rows were first.
- **`visually-hidden` text needs a positioned parent inside a scrolling container** (2026-12-01). It's
  `position: absolute`, so without one it escapes the container's clipping and lengthens the page (the Master
  Games table, through `masterGameTagBadge`).
- **An unstyled list that is a real list gets `role="list"`** (2026-12-02). Safari with VoiceOver drops the list
  semantics of any list with `list-style: none` (`list-unstyled`), so it isn't announced as a list there; the
  role puts them back. axe doesn't flag it, so check each `list-unstyled` and `list-style: none` the family has.
  Site Updates' announcements and `masterGameSummary`'s links were first.
- **A shell component's root is its landmark** (Steve, 2026-12-02): `topNavBar` is a `<header>` and
  `footerModule` a `<footer>`, so App.vue only lays them out and needs no wrapper around either.
- **A card's heading is its title** (Steve, 2026-12-03): `b-card-title`, not the header slot, whose border draws a
  line under it that the site's other cards don't have. Home's Trending and Critics Royale's groups card were
  first. `collapseCard` keeps its header: the line there marks where an opened answer starts.
- **White text on a colour or cover art is `.outlined-text`** (2026-12-05): the tag badges' 1px black outline, as a
  class in `_site.scss`, in place of soft black blurs. The Publisher's Move and Here buttons and its cover art text
  were first.
- **A framed box is `.framed-box`** (Steve, 2026-12-05): a 2px border of the orange at 35%, with 8px rounded corners,
  from `_site.scss`. Critics Royale's podium, the Publisher and Royale Publisher headers and the Royale charts were
  first. `gameNews`' league pills keep their own 1px border.
- **Label and value lines are a description list** (2026-12-04): `<dl class="label-value-list">`, each `dt` and `dd`
  in a `<div>`, the label bold beside its value, from `_site.scss`; size it with a font-size utility where it
  needs to stand out (`fs-5` in the Royale headers). Never a heading for a line that holds a value. The Royale
  headers were first.
- **A `b-popover` renders at the end of the page** (Steve, 2026-12-05): `teleport-to="body"` on every one. In place, it
  takes the text style of whatever it sits in: a black title in a `bg-primary` heading or a `table-warning` row, a grey
  or italic one beside styled text, a tag badge's outline. The Publisher's Projected Points popover was first; family
  10a did the rest, so every `b-popover` on the site has it.
- **A button that looks like a link is a `.link-button`** (Steve, 2026-12-04): a `<button type="button">` with the
  class from `_site.scss`, no box and the link colours. Not `fake-link`, which on a button keeps the browser's box,
  nor `btn-link`, which the site's `.btn` rules make bold and uppercase. `masterGamePopover`'s trigger was first.
  It underlines on hover, as links do, and fades when disabled, as buttons do (2026-12-05). A click that creates
  something and then goes to it is a button, not a link, even though it ends on a new page (Enable Royale).
- **A list of actions is a list of buttons and links** (2026-12-05): each `<li>` holds a `.link-button` that opens
  its modal (`v-b-modal` on the button) or a `router-link` that goes somewhere, never a clickable `li` with
  `fake-link`. The League page's sidebar was first; Master Game Creator's "(Settings)" and
  `possibleMasterGamesTable`'s scoped rule are the last `fake-link`s.
- **Choosing a game from a list** (Steve, 2026-12-04): the list's last column is headed Action, and each row's
  button reads Select with the game's name as hidden text ("Select Convallaria"); the game name keeps its popover,
  as everywhere. Choosing hides the search and the list and shows the game's `masterGameSummary`, the action's
  button and "Back to games", which returns to the same page of the list. Focus moves to the chosen game, and back
  to its Select button. Royale's Purchase Game was first; the league's game modals follow it.
- **Secondary buttons and badges are lighter than the surfaces they sit on** (Steve, 2026-12-04; badges 2026-12-05): `.btn-secondary` and `.badge.text-bg-secondary` are `#5c5c5c`,
  since `$secondary` is the grey of cards, modals and `bg-secondary` headers. Use `secondary` for a secondary
  action wherever it sits; `$secondary` and `bg-secondary` stay for surfaces.
- **A modal's fields are a form** (2026-12-04): a `<form id>` in the body with `@submit.prevent`, and the footer's
  action a `<b-button type="submit" form="...">`, which the `form` attribute ties to it from outside. Enter
  submits; disabling the button stops Enter too, and the handler checks the same condition. 30 modals had an
  `<input type="submit">` footer with no form, so Enter did nothing; they're listed under their families. A modal
  on b-modal's own OK keeps it and wraps its fields in a form for Enter (Create Royale Group). Royale's Change
  Publisher Name was first.
- **A long form doesn't submit on Enter** (Steve, 2026-12-04): a page of settings is a `<form @submit.prevent>` with
  no submit button, its action a `type="button"` with `@click`. With no submit button and more than one text,
  number or date field, a browser does nothing on Enter, so typing a number and pressing Enter to confirm it can't
  create the league; `@submit.prevent` catches anything that does submit. Create League was first.
- **No heading classes** (Steve, 2026-12-02). The right element in the right place, with its default look; a
  slight tweak case by case, but never `.h1` to `.h6`, which say the level and the look disagree. A heading at
  the wrong size is a heading at the wrong level, or a design that needs another look, and text styled as a
  heading is either a heading or text. Welcome's section headings were first: `h2`s that look like `h2`s.
- **A link in a paragraph is underlined** (Steve, 2026-12-02): one global rule, `p a:not(.btn)`, beside the
  alert links' in `_bootstrap-overrides.scss`. The orange is less than 3:1 against white text, so colour alone
  doesn't set a link apart (axe's `link-in-text-block`). So prose goes in a `<p>`, and a link in prose that isn't
  underlined is prose outside a `<p>`.
- **Punctuation stays against the tag before it** (2026-12-02). Prettier's `htmlWhitespaceSensitivity` is
  `css`, its default, so it no longer breaks a line between `</a>` and a following `.`, which Vue rendered as a
  space; where it must break, it writes `</a
>.`. An external-link icon followed by punctuation takes `me-0`,
  since the site's `svg { margin-right: 4px }` is for icons before text.
- **A row of links under a heading is a named `<nav>` list** (2026-12-03): a `<ul role="list">` in
  `<nav aria-label>`, and the `|` separators `aria-hidden`, so they aren't read out between the links. Master Games
  and Advanced Game Stats were first. Links that switch the page's own panels by hash set `aria-current` themselves:
  vue-router ignores the hash, so it marks every one of them the current page.
- **A link within the page is a plain `<a href="#id">`** (Steve, 2026-12-05), as Wikipedia's contents are, never a
  `router-link` with only a hash, which says "current page" on every one. The browser jumps, Bootstrap's reboot makes
  it smooth, and vue-router follows the hash. A target inside something closed needs a watch on `$route.hash` to open
  it (Discord Bot's commands). The League standings, FAQ and Discord Bot were first; Advanced Game Stats keeps its
  `router-link`s, since its hashes switch panels.
- **A select whose meaning the page already shows gets a hidden label** (2026-12-03): the year selects beside a
  page's heading get `<label class="visually-hidden">Year</label>`, as `gameNews`' toggle has.
- **Vue keeps the whitespace around text** (2026-12-03). It drops whitespace-only text between two elements, but
  not the spaces around a bare `{{ }}`: unwrapping `<span>Label:</span>` + `<span>{{ value }}</span>` onto two lines
  adds a space. Keep the inner span, or join them on one line.
- **The accessibility scan** (2026-12-01). Until the app shell is clean (family 2), every page fails the
  navbar's and footer's rules, so a family's scan is clean when the rules its own files break are gone from the
  compare's `axe.md`. From family 2 on, the UI tests assert it: `RouteSmokeTests` runs
  `Accessibility.ExpectNoViolationsAsync` (the compare's WCAG A and AA rules) on the paths in its `Accessible`
  list, at desktop and phone sizes, and a family adds its pages there when it closes. Welcome was first.
- **Buttons side by side sit in a `.button-row`** (2026-12-05): the class in `_site.scss` spaces them 0.5rem apart,
  Bootstrap's gap between modal footer buttons, and puts the same space between lines when they wrap. Buttons have
  no margin of their own any more. Alignment comes from `justify-content-*` on the row; a lone button after text
  takes `ms-2`, and buttons that follow text in a sentence go in a `span.button-row.d-inline-flex.ms-2`. Settled
  outside the page pass: [button-spacing-plan.md](button-spacing-plan.md). Every step of that plan is done, checked
  with a screenshot compare, but the full UI suite hasn't run on it yet.

### To settle with the first family that meets them

- **Heading levels in modals.** The title is an `h5`, but bodies start at `h1`, `h3` or `h4`. 14 result error
  boxes have an `<h3>Error!</h3>` heading. League Options (family 7) heads its groups with `h3`s at 1.25rem.
- **Popovers that only open on hover** (2026-12-03): about 50 icons and badges whose popovers a keyboard can't
  reach. Left for later, outside the page pass: [known-issues/hover-only-popovers.md](known-issues/hover-only-popovers.md).
- **Outline buttons without borders** (2026-12-03): the site's buttons have no border, so an outline button is white
  text until hovered. Home's quick actions are filled now. Fixed outside the page pass: `_site.scss` no longer
  takes the border off buttons, so every button has Bootstrap's border.
- **Floats beside a responsive table** (Current Bids' checkbox) keep the global `.table-responsive { width: 100% }`
  rule. It goes when that doesn't float. The royale group standings' quarter picker sits in a row with its heading
  now.
- **Large modals on small screens** (Steve, 2026-12-05; settled by 10d's first game modal). The League page has
  26 `lg` and `xl` modals, which on a phone are a full-width box over a page that scrolls.
  - **Full screen below a breakpoint** for a modal with a game search, a results table or a long form: BModal's
    `fullscreen` takes a breakpoint and gives Bootstrap's `modal-fullscreen-{bp}-down`, so the header and footer
    stay put while the body scrolls. Set on each such modal, not in `BApp`'s defaults: a short confirmation, or one
    opened over another (cancelling a bid), stays a box. `sm` or `md` is decided on the first.
  - **A drawer from the right** (`BOffcanvas placement="end"`) may suit a panel you'd read beside the page: League
    Options, the eligibility and tag overrides, Draft Schedule, Active Trades, My Current Bids and Drops. Each is a
    conversion: an offcanvas has no `ok-title`, `ok-disabled` or `@ok`, so the footer becomes a slot with its own
    buttons, and the trigger changes. `@show` still fires, so the `initialize` and `clearData` hooks keep working.
  - **No drawers from the bottom.** Bootstrap's is a fixed-height panel with no drag or snap points, worse on a
    phone than full screen. And no component that switches between a modal and a drawer by width: that's two code
    paths for every dialog.
  - **Some may be pages rather than dialogs**, Watchlist and League Options among them. Decided as each is reached.
  - **Earlier families:** Royale's Purchase Game (family 6) is the only modal done so far that justifies full
    screen: a search, a results table, then the chosen game. It goes back once 10d settles the breakpoint. League
    Options (family 7, `xl`) is read-only sections that wrap on a phone, so it's a drawer candidate rather than
    full screen. The rest are short forms and confirmations: Royale's name, icon, slogan, sell, budget, invite
    links, Create Publisher and Create Royale Group, and the Admin Console's Grant Super Drops. Conference's
    modals (family 11, four of them `lg`) decide when it's reached.

## Families

In the first pass's order. Axe counts are from the last compare (2026-12-01): 957 elements outside colour
contrast and 4 in it, over 328 scans.

### 1. Shared leaves

No pages of their own: `components/generic/` (`collapseCard`, `countdown`, `dateInput`, `loadingSpinner`,
`multiselect`, `toggleSwitch`) and `components/shared/` (`masterGamePopover`, `masterGameSummary`,
`masterGameTagBadge`, `masterGameTagSelector`, `gameSearchBox`, `statusBadge`, `gameNews`,
`siteAnnouncement`). Checked on the pages that use them, so the screenshot compare runs unfiltered.

Done (2026-12-02). The three notes below are fixed; what changed is in [Found along the way](#found-along-the-way).

- **`collapseCard`'s accordions** break `aria-allowed-attr` and `aria-required-parent` (160 elements each, on
  FAQ, Discord Bot and Welcome): the toggle is a `div` styled as a button, so its `aria-expanded` isn't allowed
  and it isn't a button (item 13), and the `header` has `role="tab"` with no `tablist` around it.
- **`toggleSwitch`** is named by its state ("On", "Sort Mode"), not by the label beside it ("Show Projections",
  "Cover Art Mode") (item 11).
- **`siteAnnouncementsWidget`**: its announcements are `b-alert`s that are always shown. Fixed copy, so divs
  (item 3)?

### 2. App shell and static pages

`App.vue`, `topNavBar`, `footerModule`, `toastHost`. Pages: `index` (Welcome, with `info/homeFAQ` and
`info/siteCounts`), `about` (also `siteCounts`), `community`, `contact`, `discord-bot`, `faq`,
`fantasy-critic-plus`, `how-to-play`, `not-found`, `site-updates`. Test signed in and signed out.

Done (2026-12-03). Every note below is fixed except `refreshBasicData`, which moved to the admin pages; what
changed is in [Found along the way](#found-along-the-way). Each page's invisible changes are a commit of its own
(20b656c58 and the six before it), and the visible ones follow, one concern each. `RouteSmokeTests` asserts a
clean axe scan on all ten pages.

- **The navbar and footer are most of the scan**: `image-alt` (the logo, Royale and Plus icons; 363 elements on
  102 scans) and `link-name` (the navbar brand, and the icon-only Patreon and Discord links; 204), on every page.
  `list` on the logged-out navbar's `ul.ms-auto`. Clearing them clears them everywhere.
- **Semantic shell:** `<header>`, `<nav>` and `<footer>`. `main` is already the page column (step 6).
- **Uncaught loads** (item 1): `siteCounts`, `about`'s donors. (`interLeagueStore.refreshBasicData` is only
  called from the Admin Console: family 12.)
- **How to Play** nests `lg-10` blocks inside the page column (step 6), and uses `<label>` for prose (item 12).
- **Welcome:** the step icons have `:style="{ color: 'd6993a' }"`, with no `#`, so they were never orange. Its
  OpenCritic link breaks `link-in-text-block`: a link in prose with no underline. The `<br>`s in the hero and
  the three steps are real line breaks, and stay.
- **Discord Bot:** three `<br>`s are left inside its parameter paragraphs, which are `<p>`s nested in `<p>`s. 25
  `<hr>`s. Its `collapseCard` header is a `<div id="how-to-use">`, now inside a `<button>`, which only takes
  phrasing content: a `<span>`.
- **`text-well`s** on About, Community, Contact, Discord Bot, Fantasy Critic Plus, How to Play and Site Updates:
  sections with headings?

### 3. Master game pages

Pages: `games` (Master Games), `master-game`, `game-changes`, `most-desired-reviews`, `top-bids-and-drops`,
`public-leagues`, `advanced-game-stats`. Components: `games/` (`masterGameDetails`, `masterGameYearStats`,
`masterGamesTable`) and `gameStats/`. `masterGameDetails` is also on Master Game Change Request.

Done (2026-12-03). Every note below is fixed; the snapshot timeouts aren't the client's. What changed is in
[Found along the way](#found-along-the-way): each page's invisible changes are a commit of their own (a7ae1b04a to
310773157, the last the sticky headings), and the visible ones follow, one concern each. `masterGameDetails` stays a
`<ul>`: most items are label and value, but the episodic note, the OpenCritic link and "Added by" aren't, so a `<dl>`
didn't fit. `RouteSmokeTests` asserts a clean axe scan on all seven pages (Master Game by its path's start).

- **Selects without a label** (item 11, axe `select-name`): the year selectors on Master Games and Public
  Leagues, and Master Games' league selector.
- **`<label>` for prose** (item 12): `masterGameDetails`, `top-bids-and-drops`.
- **`masterGamesTable`'s sticky headings** (Steve, 2026-12-01): a pixel of the scrolling rows still shows above
  the headings, and the headings move by a pixel between scrolled to the top and not. Phase C's fix sticks them
  1px higher (`top: -1px` in `_bootstrap-overrides.scss`), which may be the cause of the move.
- On the snapshot database, Most Desired Reviews and all-time Most Dreams Dashed time out locally.
- UI tests today: `MasterGamesTests`, `MasterGameDetailTests`, `GameStatsTests`, `PublicLeaguesTests`.

### 4. Request pages

`master-game-request`, `master-game-change-request`: create, delete and dismiss requests.

Done (2026-12-03), b152d7a9b to f8cce4a04; both pages are in `RouteSmokeTests`' axe assertion, signed in, the
correction page with a game.

- Both nest `lg-10` blocks inside the page column (step 6).
- Both already have a `ValidationForm`.
- UI tests today: `MasterGameRequestTests`.

### 5. Home

`home`, with `home/` (`conferenceTable`, `leagueInviteTable`, `leagueTable`, `topBidsAndDropsWidget`), and the
shared `gameNews` and `siteAnnouncement`. Captured as `home` and `home-unconfirmed-email`.

Done (2026-12-03), 1e3e56423 to the commit that closes it. Every note below is fixed; Steve's suggestions came with it:
Trending's line, the quick actions that didn't look clickable, and the phone layout. The announcement moved into a new
`home/latestAnnouncement`, and `useMediaQuery` is new. `RouteSmokeTests` asserts a clean axe scan on Home, and
`HomeTests` archives and un-archives a league.

- **`leagueTable`'s archive and unfollow** aren't on `useRequest`: not caught (item 1), and not disabled while
  they run (item 4). The archive icons already sit in buttons, but keep the `fake-link` class.
- **`<label>` for prose** (item 12) on `home`.
- **`gameNews`' "No Games Found"** is a `<p class="h4 fw-bold">`, from family 1: text styled as a heading. Plain
  text, per [Patterns](#patterns).

### 6. Critics Royale

Pages: `critics-royale`, `royale-publisher`, `royale-history`, `royale-group`, `royale-group-quarter`.
Components: `royale/` (`criticsRoyaleInfo`, `royaleGroupsWidget`, `royalePodium`, `royalePublisherGraph`,
`possibleRoyaleMasterGamesTable`) and its seven modals.

In this order, with a review between each (Steve, 2026-12-03): Critics Royale; Royale Publisher without its modals;
one modal, to settle the modal patterns; the rest of the modals; the rest of the family.

Done (2026-12-04), d4843e785 to the commit that closes it, in that order. Every note below is fixed; what changed is
in [Found along the way](#found-along-the-way).

- **Critics Royale** (2026-12-03), with `criticsRoyaleInfo`, `royaleGroupsWidget`, `royalePodium` and the page's own
  Create Royale Group modal (Steve: simple enough to do with it).
- **Royale Publisher** without its modals (2026-12-03), b3941e6e9 to 77478aaf6; then its header (70425cbc2) and
  Steve's games table (8384b9cf6 to 76d558f46). The other Royale headers followed (5999c682a and 35a4826d4).
- **The modals** (2026-12-04): Change Publisher Name set the form pattern (75ae04ca6); Icon, Slogan, Sell and Set
  Budget followed (409ec3c92 to 27ef783f3), Set Budget out of the page into `royaleSetAdvertisingBudgetForm`, and
  Purchase Game settled choosing a game from a list (b7df04caf and 572f9f5c8), with the lighter secondary buttons
  (51ebacf6c). [Patterns](#patterns) has all three.
- **The rest:** Royale History, Royale Group and its Invite Links modal, Royale Group Quarter, and Create Publisher.
  `royalePublisherGraph` needed nothing: a canvas, its colours set in script.
- `RouteSmokeTests` asserts a clean axe scan on all five pages, and `RoyaleTests` a missing group's message.

- **The group standings' quarter picker** floated beside a responsive table ([Patterns](#patterns)).
- **Unlabelled:** `royaleGroupInviteLinksModal`'s link boxes (item 11). `<label>` for prose in it and in
  `criticsRoyaleInfo` (item 12).
- **Modal submit buttons** with no form: `createRoyalePublisherForm`, and the change name, icon and slogan forms.
- `criticsRoyaleInfo` has 12 `text-well`s. Its blocks are sections with headings; the wells stay inside them.
- **For Steve:** `royale-group`'s load showed "Group not found" for any failure, a 500 included. The server now says
  so with its 404. `critics-royale`'s group lookups stay deliberately silent.

### 7. League creation and settings

Pages: `create-league`, `create-conference`, `edit-league`, `manage-drafts`. Components: `leagueSettings/`
(`DraftCreationSettings`, `leagueCreationPresets`, `leagueTagSelector`, `leagueYearSettings`,
`specialGameSlotSelector`) and `modals/leagueOptionsModal`, which the League page and Master Game Creator open.

Done (2026-12-05), 50ebf51e9 to the commit that closes it. Every note below is fixed; what changed is in
[Found along the way](#found-along-the-way). In this order: Create League with the components it uses
(`leagueYearSettings`, `leagueTagSelector`, `specialGameSlotSelector`, `DraftCreationSettings`,
`leagueCreationPresets`); the validation plan, all six steps
([league-settings-validation-plan.md](league-settings-validation-plan.md)); Create Conference; Edit League; Manage
Drafts; League Options. `RouteSmokeTests` asserts a clean axe scan on all four pages, and `LeagueViewTests` opens
League Options' Advanced Settings.

Left for later:

- `DraftCreationSettings` keeps its own "Total games to draft ... exceeds" warning, in Steve's words, beside the
  shared check's, so a single-draft page says it twice.
- Removing a special slot or a draft removes the button that had focus, so a keyboard user's focus falls to the
  page.
- Edit League's message for someone who isn't the manager is Steve's (275cb5a71).

- **Edit League's drop limits** have no labels (axe `label`, 6 elements). Fixed in `leagueYearSettings`.
- **`specialGameSlotSelector`'s tag selectors** have no label; `masterGameTagSelector` takes an `id` for one
  (item 11). Fixed.
- **vee-validate without a `ValidationForm`** (item 10): `DraftCreationSettings`, `leagueCreationPresets`,
  `leagueYearSettings`, `create-league` and `create-conference`, which decide with `leagueYearIsValid`. Planned in
  [league-settings-validation-plan.md](league-settings-validation-plan.md) (Steve, 2026-12-05), and done.
- **`<label>` for prose** (item 12): Manage Drafts' "New Special Slots". Fixed.
- **Fixed-copy `b-alert`s** (item 3): the preset step copy on both create pages, Create League's alert at its
  end, Manage Drafts' info alert. Fixed.
- Many `<hr>`s: Create League 7, Create Conference 6, `leagueYearSettings` 6. All but the one under each `h1` are
  `.topic-break` lines now.
- **Manage Drafts' card titles** are `<span class="h5">`: a heading that isn't one ([Patterns](#patterns)). Fixed.
- UI tests today: `CreateLeagueTests`, `LeagueSettingsTests`, `ConferenceTests.CreateAConference`.

### 8. Publisher

`publisher`, with the game tables only it uses: `league/gameTables/` `playerGameTable`, `publisherCoverView`,
`publisherCoverViewSlot`, and `gameNameColumn` and `slotTypeBadge`, which the League page's
`minimalPlayerGameSlotRow` also uses. Test sort mode and move mode. Captured as `publisher` and
`publisher-not-found`.

Done (2026-12-05), b8800e953 to the commit that closes it. Every note below is fixed; what changed is in
[Found along the way](#found-along-the-way). In this order: the page, its header now shared with Royale Publisher
(Steve), with `.framed-box` from the podium; `playerGameTable`; `gameNameColumn`; `slotTypeBadge`;
`publisherCoverView`; `publisherCoverViewSlot`, through a trigger slot on `masterGamePopover`. The first family to
run its compare and UI tests once, at the end: they found one problem, the hidden Move text that
`DraftingTests` matched, fixed by rendering the move buttons only in move mode. `RouteSmokeTests` asserts a clean
axe scan on `/publisher/`, and `LeagueViewTests` sorts a publisher's games in sort mode.

- **The move error** is a raw `alert-danger` div of the publisher store's `moveGameError` (item 3). Fixed.
- **`<label>` for prose** (item 12). None left: the page's two labels name their switches.
- **`publisherCoverViewSlot`** copies `masterGamePopover`'s markup around its cover art, without the keyboard
  handling `masterGamePopover` got in family 1 (focus into the popover, Escape, Tab out). A trigger slot on
  `masterGamePopover` would let it, and `hallOfFameGame`, use the real one. Fixed: `masterGamePopover` takes its trigger's
  content as a default slot, and `hideImage`.
- **Text on cover art:** `publisherCoverViewSlot`'s `.game-text` and `gameNameColumn`'s `.move-button` still
  have the four 2px black blurs the tag badges had. Give them the badges' 1px outline (step 11, tag badge
  contrast). Fixed in both, with an `.outlined-text` class.

### 9. League history and stats

Pages: `league-history`, `league-all-time-stats`. Components: `leagueAllTimeStats/` (`hallOfFameGame`,
`hallOfFameSection`), and `league/tradeSummary` and `league/leagueActionSet`, which stay in `league/` (Active
Trades uses `tradeSummary`, the admin dry run `leagueActionSet`).

Done (2026-12-05), 8ae1c8c70 to the commit that closes it. Every note below is fixed; what changed is in
[Found along the way](#found-along-the-way). In this order: `league-history`, `tradeSummary` (its sides stack on
phones, Steve), `leagueActionSet`, `league-all-time-stats`, `hallOfFameSection`, `hallOfFameGame`. The compare against
3487ceec7 showed nothing but sub-pixel noise (Back to League's arrow in its own span, the footer's Discord eyes), axe
was clean on all six scans, and `RouteSmokeTests` and `TradeTests` passed (96). `RouteSmokeTests` asserts a clean axe
scan on `/league-history/` and `/league-all-time-stats/`. The seeded database has no league with three years, no
hall of fame games and no table of more than one bid, so the full All-Time Stats page, the hall of fame and the
action set sorting were checked in the browser with stubbed responses; the compare only sees All-Time Stats' "not
available" state.

- **`league-history`'s delete message** isn't on `useRequest`: not caught, not disabled while it runs (items 1
  and 4). Fixed.
- **`tradeSummary`'s errors** are raw divs: `submit.errorInfo`, and its "Error!" list (item 3). Fixed.
- **`hallOfFameGame`** copies `masterGamePopover`'s markup too, as `publisherCoverViewSlot` did (family 8). Use
  `masterGamePopover`'s trigger slot and `hide-image`, as `publisherCoverViewSlot` does now. Fixed.
- **`hallOfFameGame`'s `.game-text`** has the same four black blurs as the Publisher's had; the `.outlined-text` class.
  Fixed.
- **Fixed copy:** All-Time Stats' "not available until you have completed at least two years" is a `b-alert`;
  the "You do not have permission" divs on both pages have `role="alert"` (item 3). Fixed on League History, whose
  private league note also had `role="info"`, which isn't a role. Fixed on All-Time Stats too.

### 10. League page

Five steps. The first pass had four, with the modals before the page; here the page comes first, its modals last
([How a family goes](#how-a-family-goes)), and Steve's visual changes to the page between them (Steve,
2026-12-05). Each still tests on the League page, captured as `league-pre-draft-manager`,
`league-drafting-manager`, `league-drafting-next-player`, `league-manager` and `league-player`.

Not captured, so covered by UI tests only: the modals opened from inside another modal (cancel a bid or drop,
edit a watchlist note) and the draft-complete modal.

**For Steve, across the page:** the draft control modals (pause, reset, skip, undo) close on OK before their
request finishes, so their errors are toasts. The page loads through the league store
(`initializeLeaguePage`), outside `useRequest`.

#### 10a. Display components

The components the page shows in its own layout: `leagueYearStandings`, `bidCountdowns`, `draftReadinessBanner`,
`draftStatusHeader`, `leagueGameSummary`, `specialAuctionInfo`, `activeBids`, `gameTables/minimalPlayerGameSlotRow`,
`gameTables/minimalPlayerGameTable`. The ones only modals use moved to 10d (Steve, 2026-12-05).

- **`<label>` for prose** (item 12): `leagueGameSummary`.
- **Fixed copy** (item 3): `specialAuctionInfo` is a `b-alert`; `activeBids`' "no games being bid upon" has
  `role="alert"`. Is `draftReadinessBanner` (`role="alert"`) news or fixed copy?

#### 10b. `leagueActions` and `league`

Including the SignalR draft updates.

- **`leagueActions`' 50 `<li v-b-modal class="fake-link">` items** become buttons (item 13), which settles
  `fake-link` ([Patterns](#patterns)).
- **The Enable Royale link** is an `href="#"`, so it can't be disabled while its request runs (items 4 and 13).
- **The copy-ID icon** sits inside the `<h1>`. A named button there would join the heading's name ("UI League
  Copy League ID"), which the UI tests find pages by, so the button has to move out of the heading (item 13).
- **The year selector** has no label (item 11, axe `select-name` on every League capture).
- **`<label>` for prose** (item 12): "Followers:".
- **The store's load error** (`hasError`) is a raw `alert-danger` div (item 3). "You do not have permission" and
  "You are set to inactive" are fixed copy with `role="alert"`.
- **The tab title** changes from the league's name to "League" when a standings link jumps to a publisher: the
  router's title hook runs on every navigation, a hash's included (it did with the old `router-link`s too).

Checked together with 10a (2026-12-05): the League, Draft and PostDraft UI tests passed (49), after the manager's
message test found the message by its text instead of its old alert role. The compare against 78f2530a6 showed
only the expected changes on the League captures (the publishers' tables at the column's width, Start Drafting!
without its indent, the Followers gap), with Steve's rounded buttons and `.button-row` on the other pages it caught;
axe is clean on every League page capture, the rest being 10d's and 10e's modals.

#### 10c. Visual changes

Steve's ideas for the page's look, once 10a and 10b have done what was planned (Steve, 2026-12-05). The page looks
fine on a desktop and fair at best below that:

- **The actions aren't a real sidebar.** They're the `col-xl-3 col-lg-4 col-md-12` column, so below 992px they
  stack above everything, and a manager scrolls past their publisher and about 40 links before reaching the
  standings.
- **Empty space beside the publishers.** From 992 to 1199px the publishers go one per row (`col-xl-6 col-lg-12`)
  beside the actions, so in a large league the actions end long before the publishers do, leaving an empty column.
- **The interesting links are buried.** All-Time Stats and View Royale Group get little attention up top, and the
  rest sits in one long list of options that reads as bland.
- **Large modals on phones.** See [Patterns](#to-settle-with-the-first-family-that-meets-them).

A sidebar comes first: one that hides, and starts hidden on small screens, would open the door to a better menu.
Nuxt UI's Sidebar is the behaviour Steve likes; BVN has no sidebar and we're not changing libraries, so it's built
from BVN's offcanvas and our own CSS. Three steps, each committed and reviewed alone:

1. **A responsive offcanvas.** `leagueActions`' list goes in a `<b-offcanvas responsive="lg" placement="start">`.
   In BVN 1.2.3 a responsive offcanvas renders in place from its breakpoint up (no teleport, backdrop or focus
   trap) and is a normal drawer below it, so the desktop looks as it does now and smaller screens open it with a
   button.
   - The modals stay outside the offcanvas. `leagueActions` renders them beside its list, so only the list moves.
   - An action in the open drawer closes the drawer before its modal opens, or two overlays fight over focus.
   - On a phone during a draft, Draft Game can't be hidden in a drawer. It needs a button where it's seen, probably
     in `draftStatusHeader`.
   - The drawer's toggle button needs a name: `STEVEWRITES`.
   - The UI tests and captures at phone widths open the drawer before clicking an action.
2. **Collapsible on the desktop.** A sidebar layout in `components/generic/`: an aside beside the content, a toggle
   button, and the collapsed state kept in localStorage. Collapsed, it slides fully away (Nuxt's default
   `offcanvas` mode), not to an icon rail, which would need an icon for each of the 40 actions.
   - Collapsed, the publishers take the full width and should go two to a row, which answers the empty space.
     Their columns are set by the screen's width today (`col-lg-12` means one per row at 992 to 1199px even with
     the room), so they need to follow the space they have: a grid that fits as many as the width allows, or a
     container query.
3. **Sticky.** While the sidebar is beside the publishers (`lg` up), it stays in view as the page scrolls past
   them.
   - `position: sticky` with a small `top` on an element inside the column, not on the column: a flex row stretches
     its columns to its height, which leaves a sticky element nowhere to move (or the column gets
     `align-self: flex-start`). The top nav isn't fixed, so nothing needs to clear it.
   - `max-height: calc(100vh - <top>)` and `overflow-y: auto`, so a manager's list, taller than most screens,
     scrolls on its own; otherwise its end is only reachable at the page's end.
   - Nothing above the page sets `overflow` now, which would stop sticky; keep it that way.
   - The catch: two scrollbars side by side can feel fiddly. Collapsing groups by default (below) helps the list
     fit.

**The sidebar's contents get redesigned once we see it working.** Ideas to start from, none decided:

- A "right now" area: one or two prominent buttons chosen by the year's state (Draft Game on your turn, Make a
  Bid and Watchlist in season, View Trades when one is proposed). The store already knows the state
  (`userIsNextInDraft`, `biddingAllowed`, `tradesAllowed`).
- Manager actions collapsed by default (`BCollapse` groups): they're used rarely and make up most of the list.
- History, All-Time Stats and Royale given more weight, perhaps as one League / History / All-Time Stats area
  with Royale beside it.
- Icons for the groups.

Any new heading or button text there is `STEVEWRITES`.

#### 10d. Player modals

- Bids and drops: `bidGameForm`, `bidCounterPickForm`, `currentBidsForm`, `dropGameForm`, `superDropGameForm`,
  `currentDropsForm`, `gameQueueForm`.
- Trades: `proposeTradeForm`, `activeTradesModal`.
- Publisher: `createPublisherForm`, `changePublisherNameForm`, `changePublisherIconForm`,
  `changePublisherSloganForm`.
- Draft: `editAutoDraftForm`, `playerDraftGameForm`, `playerDraftCounterPickForm`.
- Info: `specialAuctionsModal`, `eligibilityOverridesModal`, `tagOverridesModal`.
- Used only inside modals, moved from 10a: `possibleMasterGamesTable` (in nine modals, five of them 10e's),
  `possibleCounterPicksTable`, `gameTables/searchSlotTypeBadge`. Each goes with the first modal on this list that
  uses it.

Notes:

- **Small screens** ([Patterns](#to-settle-with-the-first-family-that-meets-them)): the first game modal settles
  full screen and its breakpoint; each modal here and in 10e is then full screen, a drawer or a box.
- `possibleMasterGamesTable` has a scoped `.fake-link` rule; check it's still used.
- **The rest of the game search** (step 7). Bid, Watchlist (`gameQueueForm`), Manager Draft and Player Draft
  repeat more than the search box: the Top Available and Watchlist buttons, the slot badges, the spinner, the
  results heading and table, "No games were found", and an identical `fetchGames`. They differ in which sources
  they offer, what choosing a game does (Watchlist adds it at once), and the unlisted game on the draft forms.
  Built here from the three player modals; Manager Draft adopts it in 10e.
- **Result errors lists** under an "Error!" heading are raw `alert-danger` divs (item 3): `bidCounterPickForm`,
  `currentBidsForm`, `dropGameForm`, `superDropGameForm`, `gameQueueForm`, `playerDraftCounterPickForm`.
- **vee-validate without a `ValidationForm`** (item 10): `bidGameForm`, `bidCounterPickForm` and
  `currentBidsForm`, which decide with `canPlaceBid`.
- **Unlabelled** (item 11): the auto draft select (axe `select-name`), `bidCounterPickForm`'s select (axe),
  `proposeTradeForm`'s game selects, `gameQueueForm`'s notes, `specialAuctionsModal`'s end time.
- **Duplicate ids** (item 14): `publisherName` (`createPublisherForm`, and 10e's `createPublisherForUserForm`),
  `newPublisherName` (`changePublisherNameForm`, and 10e's `managerEditPublishersForm`), `draftUnlistedGame`
  (`playerDraftGameForm`, and 10e's `managerDraftGameForm`).
- **Current Bids:** its table breaks `scrollable-region-focusable` at 375px, and its checkbox floats beside it
  ([Patterns](#patterns)).
- **Modal submit buttons** with no form: `createPublisherForm`, the change name, icon and slogan forms,
  `editAutoDraftForm`, `gameQueueForm`.
- **`BidTests.PlaceACounterPickBid`** fails since phase C because the calendar caught up with it: the server
  refuses the first game in the list once the counter pick deadline has passed. Pick a game it accepts.

#### 10e. Manager modals

- Players and publishers: `invitePlayerForm`, `manageActivePlayersForm`, `createPublisherForUserForm`,
  `managerEditPublishersForm`, `reassignPublisherModal`, `disconnectPlayerModal`, `removePublisherModal`,
  `removePlayerModal`, `transferManagerModal`.
- Games: `managerClaimGameForm`, `managerAssociateGameForm`, `removeGameForm`, `manuallyScoreGameForm`,
  `manuallySetWillNotReleaseForm`, `manageEligibilityOverridesModal`, `manageTagOverridesModal`.
- Draft: `managerSetAutoDraftForm`, `managerDraftGameForm`, `managerDraftCounterPickForm`, `editDraftOrderForm`,
  `setPauseModal`, `resetDraftModal`, `undoLastDraftActionModal`, `skipCurrentDraftPickModal`,
  `draftScheduleModal`, `startDraftModal`, `draftCompleteModal`.
- League: `changeLeagueOptionsForm`, `addNewLeagueYearForm`, `managerMessageModal`, `underReviewModal`.

Notes:

- **Unlabelled** (item 11): `manageTagOverridesModal`'s tag selector (`masterGameTagSelector` takes an `id`); the
  confirmation boxes in `removePublisherModal`, `reassignPublisherModal`,
  `resetDraftModal` (axe `label`) and `skipCurrentDraftPickModal`, whose instruction is an alert above them;
  `managerSetAutoDraftForm`'s three selects (axe `select-name`).
- **`<label>` for prose** (item 12): `editDraftOrderForm` (and its "Drag and drop" hint), `invitePlayerForm`, the
  "Selected Game" lines in the override and associate modals.
- **Add Publisher Game** (`managerClaimGameForm`): its Counter Pick checkbox sits below and left of its label;
  the label comes first, and both are in a `<span>` inside the `form-check` (phase C, dark modals).
- **Manager Draft** adopts 10d's game search, and its `draftUnlistedGame` id is the duplicate of Player Draft's.
- **Fixed copy:** `changeLeagueOptionsForm`'s info alert is a `b-alert` (item 3).
- **Modal submit buttons** with no form: `addNewLeagueYearForm`, `changeLeagueOptionsForm`,
  `createPublisherForUserForm`, `disconnectPlayerModal`, `invitePlayerForm`, `manageActivePlayersForm`,
  `managerEditPublishersForm`, `managerMessageModal`, `managerSetAutoDraftForm`, `reassignPublisherModal`,
  `removePlayerModal`, `removePublisherModal`, `underReviewModal`.

### 11. Conference

Pages: `conference`, `conference-history`. Components: `conference/` (`conferenceManagerActions`,
`conferenceYearStandings`) and its ten modals. Captured as `conference-manager`.

- **Assign Players' drag list** is the last colour-contrast failure in the app (4 elements).
- **The Enable Royale link and the copy-ID icon**, as on the League page (items 4 and 13).
- **The year selector** has no label (item 11, axe `select-name`).
- **`<label>` for prose** (item 12): `invitePlayers`.
- **The store's load error** (`hasError`) is a raw div on both pages (item 3). Conference History's "Conference
  Manager Messages would show up here" is a `b-alert` of fixed copy.
- **Modal submit buttons** with no form: `addLeagueToConference`, `addNewConferenceYear`, `assignPlayers`,
  `conferenceManagerMessageModal`, `editConferenceSettings`, `manageActivePlayers`, `renewLeagueForNewYear`.
- **For Steve:** the pages load through the conference store, outside `useRequest`.
- UI tests today: `ConferenceTests`.

### 12. Admin pages

Pages: `admin-console` (with `admin/recentJobsTable` and `admin/serviceMonitor`), `admin-support-tickets`,
`admin-site-announcements`, `active-master-game-requests`, `active-master-game-change-requests`,
`pending-master-game-updates`, `master-game-creator`, `master-game-editor`, `action-processing-dry-run-results`.

- **Master Game Creator and Editor** nest `lg-10` blocks inside the page column (step 6).
- **Master Game Creator's "(Settings)"** is a `span` with `v-b-modal` and `fake-link` (item 13).
- **Unlabelled** (item 11): the Admin Console's confirmation box (Grant Super Drops, axe `label`), and an
  autocomplete on Master Game Editor (axe `label`), which is `masterGameTagSelector`'s `multiselect`; Master
  Game Creator's is the same, under the same `<h3>Tags</h3>`. The Recent Jobs filters' two `multiselect`s have
  only their placeholders, which go once a choice is made. `multiselect` and `masterGameTagSelector` take an
  `id` for a `<label for>` to point at.
- **The Admin Console's table** breaks `scrollable-region-focusable` at 375px.
- **`b-dropdown-item-button`** (bootstrap-vue-next 1.2.3) gives each item `role="menu"`, so a screen reader
  announces a menu with no name: the Admin Console's Other Jobs and the year menus. The library's; work around it
  or leave it.
- The admin pages' one banner for "the last thing you did" follows step 7's convention for it.
- **Uncaught load** (item 1): `interLeagueStore.refreshBasicData`, which the Admin Console calls.

### 13. Page headers

After the other families, across every page: the line under each page's heading becomes one global CSS rule, and
the `<hr>`s that draw it today go (Steve, 2026-12-05). An `<hr>` there isn't a break between topics, since none has
started; a screen reader announces "separator" after every page's heading. One rule for every page also makes each
page have exactly one real heading for it to sit under.

Where the rule goes is to settle when the family starts:

- **On every `h1`.** Closest to "always", but it splits the heading from what sits under it, and draws lines
  inside the pages that lay out a header of their own (below).
- **On the `h1`, with those header layouts opting out through one class.** Quick, but it brings the exceptions
  back.
- **On a `<header>` wrapping each page's heading block**: the `h1` with any back link or buttons, the line under
  the whole block. The pages with header layouts already have the wrapper. Claude's suggestion.

The pages as of 2026-12-05; families 8 to 12 may change them:

- **`h1` then `<hr>`** (11): About, Community, Contact, Create Conference, Create League, Discord Bot, FAQ, Master
  Game Change Request, Master Game Request, Site Updates, Top Bids and Drops. The same look, without the `<hr>`.
- **`h1`, then buttons or a back link, then `<hr>`** (10): Active Master Game Requests, Active Master Game Change
  Requests, Site Announcements, Support Tickets, Master Game Creator, Master Game Editor, Pending Discord Game
  Updates, Conference History, Edit League, Manage Drafts. On the `h1`, the line moves above the buttons or link.
- **`h1` with no `<hr>`** (9): Action Processing Dry Run Results, Admin Console, Advanced Game Stats, Game Changes,
  How to Play (its `<hr>` comes after the intro well), League All Time Stats, League History, Most Desired Reviews,
  Not Found. Each gains a line.
- **A header layout of its own** (16): League and Conference (name beside links in a flex row), Master Games and
  Public Leagues (beside a year select), Master Game (in a column beside the cover art), Publisher (two `h1`s, one
  per layout), Royale Publisher, Royale Group, Royale Group Quarter and Royale History (in the grey
  `publisher-header` boxes), Critics Royale (two `h1`s: the logo from 1000px, the text below), Fantasy Critic Plus
  (a logo, `mb-0`), Home (in the welcome well) and Welcome (the hero, over the background).
- **The account pages** are Razor. Check whether they load the same stylesheet before the rule lands.

Screenshot compare unfiltered, since every page changes.

## Found along the way

Bugs found, and every deliberate change in behaviour or appearance. The rows logged before the pass started
(colour contrast and the sweeps) are in the main plan's log, as step 11.

| Family | Where | What | Fix |
|---|---|---|---|
| 1 | FAQ, Discord Bot, Welcome, League History, trade summaries | `collapseCard`'s toggle was a `div`: no keyboard, and tab roles with no tablist (axe, 160 elements each) | A button, so it takes focus and opens with Enter or Space; looks the same |
| 1 | `countdown` | Stopped for good once finished, so a new end time would have shown frozen. Nothing changes a mounted countdown's end time yet | Starts over when its end time changes |
| 1 | Bid, watchlist and draft modals | Bug of mine: 77022a319 centred `loadingSpinner` with `d-flex`, whose `!important` beat `v-show`, so those spinners never hid. Never released; the compare caught it | Fixed in fc28a9123; no display utilities on a component's root ([Patterns](#patterns)) |
| 1 | Master Game Editor and Creator, Recent Jobs filters, Manage Tag Overrides, special slots | `multiselect`'s input couldn't be labelled: its root is a `div` and BAutocomplete doesn't inherit attributes | `multiselect` and `masterGameTagSelector` take an `id`; the callers get their labels in their families |
| 1 | League (View Mode, Show Projections), Publisher (Cover Art Mode, Sort Mode), Home and League (Recent), Admin Console (two) | `toggleSwitch` was named by its state ("On", "Draft Order"), and its focus didn't show | A switch named by its label, with its state as the description, and Bootstrap's focus ring; the Admin Console's text became labels; hidden labels for Sort Mode and Recent |
| 1 | Every game name | `masterGamePopover`'s trigger was a link to nowhere. The popover is at the end of the body, so its links could only be reached by tabbing through the rest of the page, and Escape didn't close it | A button with `aria-expanded`. Opening moves focus into the popover (a focus ring around it when opened by keyboard); Escape, or tabbing out of either end, closes it back to the game name |
| 1 | The master game popover and the game modals' summary | Percent Published and Percent Counter Picked had a double gap before their values | One gap, like the other lines |
| 1 | The master game popover and the game modals' summary | "Image Provided by GG\|" as loud as the links | Smaller, normal weight |
| 1 | Every tag badge | Each badge carried its hidden popover inline (about 60 on Master Games); the description opened only on hover; a short badge read "NGF" | Popover lazy and teleported; the badge text takes focus, which opens the description; a short badge reads its full name. Each badge is a Tab stop now |
| 1 | Every full-name tag badge | A trailing space left more room on the right | Centred, so a few pixels narrower |
| 1 | Home, League | Switching between upcoming and recent releases kept the page, so it could open on an empty page (item 6) | Back to page 1 |
| 1 | Home | The announcement was a `b-alert` that always shows: a screen reader read it out, interrupting, as Home loaded, and it was a Tab stop | A plain alert in its own `siteAnnouncement`; Home shows the latest under its heading, Site Updates lists them all |
| 1 | Every master game popover | BPopover gives it `role="tooltip"`, set after the attributes we pass, though it holds links | Left: the library's |
| 2 | Every page | A keyboard user tabbed through the navbar's 14 or so links before reaching the page | A "Skip to content" button, shown over the logo on the first Tab, moves focus to `<main>` |
| 2 | Navbar, 768 to 1200px | The minimal logo is a separate export whose emblem draws about half a pixel off the full logo's, so the emblem jumped when resizing past 768 or 1200px (Steve) | One image: the full logo, cropped to its emblem's 46px there. The links after it sit about 1px further right. The account pages' Razor layout still swaps the two files |
| 2 | Footer | Main's global `.container` rule (at most 1200px, 45px padding) went with phase C's container defaults, so the footer's links touched the screen's edges on a phone and spread out to 1320px wide (Steve) | Main's spacing back, in the footer's own style: at most 1200px, 30px in from each edge. One flex row in place of the container, row and columns |
| 2 | Footer | Most links had a `title` repeating their text, so hovering showed it again as a tooltip | Gone |
| 2 | Every toast | BToast is an assertive alert by default, so a screen reader broke off for "League ID copied to clipboard." | Toasts other than danger ones are polite status messages; errors stay alerts |
| 2 | Welcome's step and feature icons | Their colour was `d6993a` with no `#`. Chrome accepts that in an SVG's inline style, so they were orange there; other browsers may have drawn them white | `text-primary`: the same in Chrome, orange everywhere |
| 2 | Links in paragraphs: About, Community, Contact, Discord Bot, Edit League, Fantasy Critic Plus, How to Play, Master Game Change Request, Welcome | Told apart from the text around them only by colour, below 3:1 (axe) | Underlined (one global rule) |
| 2 | Welcome | Three `h1`s; "Play free forever!" and "Critics Royale!" head sections of the page | `h2`s with an `h2`'s look, a step smaller (Steve: no heading classes) |
| 2 | Welcome, About: site counts | Each count was an `h3` and its label an `h4`, so "8,256" was a heading; a failed load left the section empty | A description list, label then count, with the count still shown above it; a little looser, at body text's line height. Loads through `useRequest`: a spinner, and an alert if it fails |
| 2 | Links, bold text and their punctuation: About, Community, Contact, Discord Bot, Edit League, FAQ, Fantasy Critic Plus, Welcome, Critics Royale's info, Royale Publisher's modals, and the League and Manage Drafts pages | Prettier broke the line between a tag and the punctuation after it, which Vue renders as a space: "opencritic.com ." (43 places). An external-link icon's margin left a gap before the punctuation too | Joined, and Prettier keeps them joined (`htmlWhitespaceSensitivity: css`); the 12 external-link icons followed by punctuation have no right margin |
| 2 | About, Discord Bot, Community | Headings skipped levels: About's h4s under h2s, Discord Bot's h4s and its commands' h5s; Community's first section was an h3 beside h2s | One level up each, so a little larger |
| 2 | Discord Bot, FAQ, How to Play, Not Found | Text styled as a heading: the unofficial bots' note, two list lead-ins, How to Play's closing line, "There isn't a page here." | Text with its default look. How to Play's step numbers were h1s: spans at `fs-1`, hidden from screen readers, since the ordered list numbers the steps |
| 2 | FAQ, Discord Bot, How to Play, Contact | Answers, command descriptions, step blurbs and wells were bare text, spans or labels (item 12) | Paragraphs: their links are underlined, text before a list gets a paragraph's space, and the step blurbs lose the label's bold |
| 2 | How to Play | Its sections sat in a col-lg-10 inside the page column, so from lg up they were narrower than the page, and than on main | The page column's width |
| 2 | About, Site Updates | About's donors load wasn't caught; Site Updates showed "No site updates have been posted yet." when its load failed (items 1 and 7) | `useRequest`: an alert on failure; Site Updates shows the spinner while loading and the empty message only after a load that succeeded |
| 2 | FAQ, How to Play | Links whose `title` repeated their text | Gone |
| 2 | About, Community, Contact, Discord Bot, FAQ, Fantasy Critic Plus, How to Play | Obvious typos: recieve (8), seperate (3), reccommend (2), partipate, thier, "let's you", "it's accuracy", "is great shape", "can chose an icon", "made of up of", "the player that choose last", "account(can't" | Fixed; nothing else in the copy changed |
| 2 | Welcome | Every page sits in `<main>`'s `col-md-10`, so the grey sections that ran edge to edge on main became boxes (Steve) | A `fullWidth` route flag gives Welcome all of `<main>`, as every page had on main, and each section takes main's width again: Play Free, Critics Royale and the counts edge to edge, the rest in the middle ten columns |
| 2 | About | Its site counts lost their edge-to-edge grey section the same way (Steve) | `fullWidth` too: the text in the middle ten columns as on main, the counts edge to edge |
| 3 | Master Games, Public Leagues | The year selects, Master Games' league select and the table's sort direction had no name (axe `select-name`, 8 elements) | Hidden "Year" labels, the league's label pointed at its select, "Sort direction" |
| 3 | Master Games, Advanced Game Stats | The links under the heading were loose links with a bare "\|" read out between each | A named nav list; the separators are hidden from screen readers |
| 3 | Advanced Game Stats | vue-router ignores the hash, so all three section links said they were the current page | Only the open section's link says so |
| 3 | Master Game | The leagues under Your Leagues with this Game were plain links, so opening one reloaded the whole app | Router links |
| 3 | Game Changes | Which of All, New games and Changes was chosen showed only by colour | The chosen button says it's pressed |
| 3 | Top Bids and Drops, Master Game Change Request | The two-seasons note and a game's special notes were announced alerts of fixed copy; "Select a year:" was a label for nothing (items 3 and 12) | Plain alerts and a span; they look the same |
| 3 | Master Games table | Stuck 1px higher (phase C), the headings moved up a pixel once scrolled, and stayed there after scrolling back up (Steve) | The scroll box draws the table's top line, so the headings stick where they rest and no rows show above them |
| 3 | Master Games | A new year kept the chosen league, from the old year, and asked for its games in the new year (item 6) | Back to no league, and the league filters cleared |
| 3 | Public Leagues | A new year kept the page, which the new list might not have (item 6) | Back to page 1 |
| 3 | Master Game | Going back or forward to another game showed the old game's details and leagues until the new one loaded, and kept the old game's year stats and chart | Cleared first; the year stats start over with the new game, and it reloads only when the ID changes |
| 3 | Master Game, Master Game Change Request | The Tags and Special Notes headings were h4s under h2s | h3s, a little larger |
| 3 | Master Game | An episodic game's averaged score note was a label for nothing (item 12) | A paragraph, without the label's bold |
| 3 | Master Game | Typos: "caluclated", and "earlist" in the Minimum Release Date popover | Fixed |
| 4 | Master Game Request, Master Game Change Request | Their wells sat in a col-lg-10 inside the page column, the correction page's game in a second one, so from lg up they were narrower than the page | The page column's width; the game is a section under its name |
| 4 | Master Game Request, Master Game Change Request | My Current Requests was an h3 under the h1 | An h2 in a section, a little larger |
| 4 | Master Game Request, Master Game Change Request | "Master Game request made." and "was deleted." were plain alerts that never cleared, so after sending and cancelling both showed | Announced alerts; each action's message replaces the last |
| 4 | Master Game Request | With the release date box ticked and no date chosen, a leftover estimate enabled Submit and was sent (item 8). The boxes stayed ticked after sending | Submit wants the date the box asks for, and an estimate that isn't only spaces; values are sent trimmed, and sending clears the boxes too |
| 4 | Master Game Change Request | Another game in the URL kept the old game and what was typed for it until the new one loaded, or for good if it failed (items 6 and 9) | Cleared first; values sent trimmed |
| 5 | Home | Trending's heading was in a card header, with a line under it the other cards don't have (Steve) | A card title like theirs. Its links lose a `title` repeating "Trending" |
| 5 | Home | Top Drops sorted by attempted drops, but its one column is successful drops, so the numbers could be out of order and the column showed no sort arrow | Sorted by the drops it shows |
| 5 | Home | No h1: the welcome was an h2, Leagues and Popular Public Leagues h4s, My Upcoming Releases an h3, "View All" an h5 | The welcome is the h1, at an h1's size; the four card titles are h2s at 25px; "View All" is a plain link |
| 5 | Home | "You are not in any leagues!" and "You are not following any public leagues!" were labels for nothing (item 12) | Paragraphs, without the label's bold |
| 5 | Home | While loading, the cards showed what an empty load would ("You are not in any leagues!"); after a failed load they stayed so under the alert, Trending's spinner turning for good (items 1 and 7) | A spinner in place of the cards while they load, the alert if the load fails, the cards only after a load that worked. Trending's own spinner is gone |
| 5 | Home | `<hr>`s spaced the cards, and the public leagues table ran past its card's padding | Bootstrap's gutters; the table lines up with its heading, so long league names wrap their hourglass sooner |
| 5 | Home | The quick actions were links announced as buttons, in a toolbar promising arrow keys it didn't have. Outline buttons, which the site draws without a border, so they looked like plain text (Steve) | A "Quick actions" nav list of filled buttons, Admin Console grey. From lg, one row under the welcome heading, each button as wide as its label, and the announcement full width below them, not in a column beside them (Steve); below lg, two columns; Admin Console left out, not hidden, for a user who can't open it. The other outline buttons got their borders back outside the page pass |
| 5 | Home, below lg | The welcome, its actions and the whole announcement filled a phone's first screen, so the leagues started below it (Steve) | The announcement follows the Leagues card, moved in the page, not reordered with CSS |
| 5 | Home | Each league, invite and conference row's icon was a second, nameless link to it: a bare "link" to a screen reader, and a Tab stop | Hidden from both; a click still opens it |
| 5 | Home | Archiving moved the league before its request and stayed moved if it failed; archive and unfollow weren't caught and could be sent twice (items 1 and 4) | `useRequest`: an alert if one fails, the buttons disabled while it runs, the league moved once the server agrees |
| 5 | Home, League | gameNews's "No Games Found" was text styled as an h4 | Plain text |
| 5 | Screenshot compare | `home-unconfirmed-email`'s user had confirmed their email, as every test user does, so the capture never showed Home's alert | It registers without confirming |
| 6 | Critics Royale | The logo had no alt text (axe `image-alt`), and from 1000px up, where the logo shows in place of the heading, the page had no h1 | The logo is the h1, named "Critics Royale"; below 1000px the text h1 as before |
| 6 | Critics Royale | Top 10 Publisher Statistics and the info blocks' headings were h3s after the Royale Groups card's h2, so they read as part of it | h2s, a little larger |
| 6 | Critics Royale | "The following tags are banned:" was a label for nothing (item 12) | A paragraph, without the label's bold |
| 6 | Critics Royale | Royale Groups' heading was in a card header, with a line under it (Steve) | A card title, like Home's cards |
| 6 | Critics Royale | Searching groups with one character only cleared the results (item 8) | Search is disabled until two characters besides spaces |
| 6 | Critics Royale | A group of one read "1 members" | "1 member" |
| 6 | Critics Royale | Featured's and Search's member counts were grey, My Groups' white | White in all three (Steve) |
| 6 | Critics Royale | The group lists were one-column tables with their headers hidden | List groups, as lists (Steve): rounded, on the theme's list background in place of the striped grey |
| 6 | Critics Royale | The podium read second, first, third, its order on the stand, to a screen reader and to Tab | An ordered list in ranking order; CSS `order` stands second on the left, so it looks the same |
| 6 | Royale Publisher | Player Name, Year/Quarter and Rank were h4s, Total Points an h2 and Remaining Budget an h4, the slogan an h2: text styled as headings. The Year/Quarter link was told apart from its line only by colour (axe `link-in-text-block`) | Two description lists, bold labels beside their values at 1.25rem, so smaller; the slogan a paragraph. The link is its whole value |
| 6 | Royale Publisher | Blank while loading; another publisher showed the old one until it loaded, or for good if it failed (item 6) | A spinner while it loads; a new publisher clears the old one first |
| 6 | Royale Publisher | Total Points and Remaining Budget sat under the header, the win badges between, the buttons in a column beside them, and a line under it all (Steve) | The header holds it all: icon, name, slogan, one list of the five details, badges, and the buttons on the right, centred; below lg the buttons go under the details. The Change buttons are dark, since the site's grey is the header's. No line |
| 6 | Royale Publisher | Total Points showed every decimal the server sent (80.4198) | Two decimals, as everywhere else |
| 6 | Royale Publisher | Set Budget was a small button beside the amount (Steve) | The amount is the button, a `.link-button` with a pencil, named "Set advertising budget: $…" |
| 6 | Royale Publisher | Locks In and Sell were two columns, and a game's lock wasn't reported until the server's lock date check caught up (Steve) | One Actions column: "Locked", or Sell with the countdown under it. The cell decides on `locked` alone |
| 6 | Royale History, Royale Group, Royale Group Quarter | Their headers' Player, Managed by, member count and Year/Quarter lines were h4s; the Year/Quarter link was told apart only by colour (axe `link-in-text-block`); a group of one read "1 members" | Description lists as on Royale Publisher, and the member count a paragraph, all at 1.25rem; "1 member" |
| 6 | Royale's Change Publisher Name | Enter did nothing: the box sat in a div and Change Name was an input type=submit in the footer, with no form | A form; Change Name submits it, so Enter changes the name. Looks the same |
| Global | Every modal's close button | The white × turned black on hover, against the black header (Steve) | White on hover, dimmed slightly |
| 6 | Royale's Change Publisher Icon and Slogan | Enter did nothing (no form), and the slogan was sent untrimmed (item 8) | Forms, so Enter submits; the slogan is trimmed. They look the same |
| 6 | Royale's Sell and Set Budget | They closed on OK and left the request to the page, so a failure showed on the page under "You can't sell that game." with the modal gone; Set Budget sent anything typed, empty or over $10, and Enter did nothing | Each makes its own request: OK disabled while it runs, the server's message in the modal, closing only once it works. Set Budget's OK is disabled until the budget is from 0 to 10, cents allowed, and Enter sets it |
| 6 | Royale's Purchase Game | Choosing a game added "Selected Game: X" under the search and table, which stayed | The search and table hide; the game's full summary shows with its Purchase button and "Back to games", which returns to the same page. Focus follows |
| 6 | Royale's Purchase Game | The Select buttons' column had no heading, and every button was named "Select" | Headed Action; each button is named with its game, "Select Convallaria" |
| Global | Every secondary button | `$secondary` is the grey of cards, modals and bg-secondary headers, so secondary buttons on them disappeared: Purchase Game's List Games, Royale Publisher's Change buttons (Steve) | `.btn-secondary` is a lighter grey, `#5c5c5c`, everywhere, Home's Admin Console button and every modal's Cancel included. `collapseCard`'s headers keep the card's grey (Steve), so the accordions look as they did |
| 6 | Royale's Create Publisher | Enter did nothing: the box sat in a div and the button was an input type=submit in the footer | A form, so Enter creates the publisher. Looks the same |
| 6 | Royale Group | Any failed load said "Group not found.", a 500 included; joining loaded the group twice | The server's message for a 404, "Failed to load the group." otherwise, in a red alert where the yellow one was; one load per group |
| 6 | Royale Group | "You have joined the group!" was a plain alert | An announced one: it appears because something happened |
| 6 | Royale Group | Manager Actions and Members were h3s under the h1; every Remove button was named "Remove" | h2s in sections, a little larger; "Remove <player>" |
| 6 | Royale's Invite Links | The instruction was a label for nothing, the link boxes had no labels, the Copy and Deactivate buttons didn't say which link (items 11 and 12). The links pointed at /royaleGroup/, which only worked through a redirect | A paragraph, "Invite link 1" and "2", buttons naming their link; links to /royale-group/ |
| 6 | Royale Group Quarter | Any failed load said "Group or quarter not found."; the quarter picker floated above the table, right; Total Points showed every decimal | The server's message for a 404, a fallback otherwise; the picker in a row with the Standings heading, a nav named Quarter; two decimals |
| 6 | Create Royale Group | A failure was a toast behind the modal; OK could be sent twice or with a blank name; Enter did nothing; a cancelled name was there next time (items 1, 2, 4, 8 and 9) | The error in an alert at the top of the modal; OK disabled until there's a name and while it runs; Enter creates the group; it starts afresh each time it opens |
| 7 | Create League | The chosen preset's level, player count and mode sat on a darker tint of the info blue, made to set off white text. Since the info alert's text went black (phase C), they were black on dark blue (Steve) | The theme's orange with black text (`text-bg-primary`, 8.5:1), so they stand out from the blue (Steve) |
| 7 | Create League, Create Conference, Edit League: league settings | The drop limit table's six inputs had no names (axe `label` on Edit League) | Each named by its row and column: "Will Release Number", "Will Release Unlimited?". Looks the same. Since replaced by the cards below |
| 7 | Create League, Create Conference, Edit League: league settings | Advanced Settings opened from a clickable h3, which a keyboard couldn't reach (item 13) | A button inside the heading, styled as the heading; it takes focus and opens with Enter or Space |
| 7 | Create League, Create Conference, Edit League: league settings | The topic headings (Draft, Bidding, Trade, Game Dropping, Eligibility, Special Game Slots, Advanced) were h3s straight under the h1, and on Create League before an h2; each caller drew Draft Settings' own | h2s in sections, a little larger; the component draws Draft Settings' heading around its slot. The special slots' titles are h3s under them, a little larger |
| 7 | Create League, Create Conference, Edit League: league settings | Obvious typos: "can chose", "overriden", "ineligble", "it's release status" | Fixed |
| 7 | League settings: Eligibility | Banned Tags and Allowed Tags were bold spans over plain divs | Headings over named lists ("Banned Tags, list, 9 items"); they look the same |
| 7 | League settings: Eligibility and Special Game Slots | The tag warnings (non-standard settings, early access, Port, slots without tags) were plain alerts shown and hidden, so a screen reader wasn't told when one appeared (item 3) | Announced alerts; they look the same |
| 7 | League settings: Special Game Slots | Each slot's tag box had no label (item 11), and every Remove button was named "Remove" | "Tags for Special Slot 1", hidden; "Remove Special Slot 1" |
| 7 | League settings: Eligibility | "Drag and Drop to Re-arrange" was an h5, a heading with nothing under it | Bold text with the tag rows' grip icon, centred beside Reset Changes, so it reads as an instruction, not prose (Steve) |
| 7 | Create League | A field's error (a minimum bid of 200, a drop limit of 150, games to draft of 0) left Create League enabled, and the server refused it or, for the bid, saved it; a special slot without a tag or too many games to draft only warned. Counter picks over 20 disabled it with no reason given (item 10) | One set of rules: the fields' and the shared checks'. Any of them disables Create League, and the warning lists what spans fields in the server's words. Counter picks are allowed up to the standard games and 50, as the server allows (Steve) |
| 7 | Create Conference | The same as Create League: field errors and the shared checks didn't block Create Conference, and counter picks over 20 did with no reason (item 10) | The same rules as Create League, and the same list of problems |
| 7 | Edit League | Field errors didn't block Confirm Settings, nor did games to draft over the standard games; counter picks over 20 did with no reason (item 10) | The same rules as Create League; the problems are listed under "Some of your settings are invalid." |
| 7 | Manage Drafts | Nothing was checked but the name and the new special slots' count: a draft of no games, more counter picks to draft than games, negative numbers or a tagless special slot went to the server, which refused most of them and saved the tagless slot (item 10) | Each form checks its fields and lists what spans them; Save and Add Draft wait for both. Additional counter picks are limited to the room the standard games leave |
| 7 | Create Conference | The chosen preset's highlights were black text on a dark tint of the info blue, as Create League's were; "as it's league manager" | The theme's orange with black text, as on Create League; "its" |
| 7 | Create Conference | Its warnings said "Can't create league. Enter a league name.", though the page wants a conference name and a primary league name; no line above the Reminder, as Create League has (Steve) | "Can't create conference. Enter a conference name and a primary league name.", and "Can't create conference." on the other two; the line above the Reminder |
| 7 | Edit League | Blank while the league loaded; going to another league or year in the app kept the old one's settings on screen, and never loaded the new one (items 6 and 9) | A spinner while it loads; a new league or year clears the old settings first and loads its own |
| 7 | Manage Drafts | Each draft's title was a span styled as an h5, and Add Another Draft an h3 under the h1 | h2s: the draft titles at 25px, as Home's card titles, so a little larger; Add Another Draft at an h2's size. The line above it is `.topic-break` |
| 7 | Manage Drafts | "New Special Slots (optional)" was a label for nothing (item 12); the Additional Standard Games note a b-alert of fixed copy (item 3); Enter did nothing in the edit form | The text names its group; the note is the box's description; Enter saves an edited draft, but not a new one, a longer form |
| Global | Every secondary badge: Manage Drafts' and the Draft Schedule modal's "Not Started", the Admin Console's Queued jobs and Off services, Master Game Change Request's missing link badges | `$secondary` is the grey of cards and modals, so a secondary badge on one lost its background and read as loose bold text (Steve) | The buttons' lighter grey, `#5c5c5c`, everywhere |
| 7 | Manage Drafts; league settings | Add Draft sat on the left under Add Special Slot on the right, so the form's main action didn't read as one (Steve) | Add Draft on the right, Add Special Slot on the left, in the same rows; Add Special Slot is on the left on Create League, Create Conference and Edit League too |
| 7 | League Options (League page, Master Game Creator) | One ungrouped table of 26 rows, about 1,400px tall in a narrow modal; long labels wrapped; related settings apart (Steve: grown too far) | A wide modal of description lists under the settings page's topics, in two columns: Roster, Drafts (multi-draft leagues), Bidding, Trade, Game Dropping, Eligibility, Other Options, and a collapsed Advanced Settings. Standard games and counter picks say how many are drafted; the three drop limits are a list of their own under Droppable Games (Steve). About 540px tall |
| 7 | League settings: Game Dropping | The drop limits were a bordered table with an empty corner, labels and checkboxes out of line with the inputs, and a number that vanished when Unlimited was ticked (Steve: too plain) | Three cards on the tag lists' grey, side by side from md: the limit's name, the FAQ's sentence explaining it (Steve), then its number and an Unlimited switch, lined up across the cards. Unlimited hides the number |
| 7 | League settings: drafts | With two or more drafts, each draft's fields had the same labels, with nothing to say which draft; the over-the-total warning wasn't announced (item 3) | Each draft a group named "Draft 2"; the warning an announced alert. Looks the same |
| 7 | Create League, Create Conference: presets | The hints under the player count and experience level, and the game modes list, weren't tied to their fields | Each is its field's description, read with it; the list is a list in Safari too. Looks the same |
| 8 | Publisher | Blank while it loaded; a publisher's load could land after Previous or Next had asked for another (item 5) | A spinner while it loads; reloads only when the publisher changes, and an old load is ignored |
| 8 | Publisher | The move error was a plain alert shown with `v-show`, so not announced (item 3); Confirm Positions could be sent twice (item 4); a failed reload after moving went uncaught (item 1) | An announced alert; Confirm Positions and Cancel Movement disabled while it runs; a failed reload shows in the same alert |
| 8 | Publisher | The header was a dark box only as wide as its text: the name an h1, the slogan an h2, Player Name and the league link h4s, the budget and drop counts a small bulleted list (Steve: never loved it) | Royale Publisher's full width on the site's grey, with the Critics Royale podium's border (Steve); the icon still beside the name and slogan (Steve), the slogan a paragraph a step smaller; one description list of the seven details at 1.25rem across the header's width. The league link is its name alone. On a phone a value goes under a label too long to share its line |
| 8 | Publisher | The ineligible slots warning's two lead-ins were bare text; "eligble" | Paragraphs, with a paragraph's space before each list; "eligible" |
| 8 | Publisher, cover art view | Player Name and League were h4s; the GG\| logo had no alt, so its link had no name (axe `image-alt`) | A description list as in the header, the values at normal weight; the logo's alt is Steve's to write |
| 8 | Royale Publisher | The icon had a column of its own beside the whole header, squeezing the details on a phone; the slogan was a small paragraph after a ~ (Steve) | The Publisher page's layout: the icon beside the name and slogan, the details under them across the full width; the slogan italic and bold at 1.75rem, no ~. Its 2px orange border is the podium's: the orange at 35%, rounded (Steve) |
| 8 | Critics Royale's podium, Publisher, Royale Publisher, the Royale charts (Critics Royale, Royale Publisher, Royale Group Quarter) | The podium's and charts' 1px border at 35% orange was a little faint (Steve) | 2px, from one `.framed-box` class, on the podium, both publisher headers and the three charts |
| 8 | Publisher: move mode | Every game's button was named "Move" | Each is named with its game, as hidden text ("Move Convallaria"). Looks the same |
| 8 | Publisher, League: Ineligible Game popover | "Errors" was an h5, a heading alone in a popover whose title isn't one | A lead-in paragraph, "Errors:", at body text's size and weight |
| 8 | Publisher: move mode | The Move and Here buttons' white text had four 2px black blurs | The tag badges' 1px black outline, now an `.outlined-text` class, so the text is crisper |
| 8 | Publisher: slot badges | A screen reader read REG, DRP, CPK and FLX as their letters | Their full names, as hidden text: "Regular Slot", "Dropped", "Counter Pick", "Flex Slot". Looks the same |
| 8 | Publisher: cover art view | The slots were bare divs | A list, so a screen reader hears how many slots there are. Looks the same |
| 8 | Publisher: cover art view | Each cover was a link to nowhere with its own copy of the game popover, without family 1's keyboard handling; its alt was "Cover Image". A custom game and an empty slot were links with nothing to open | The cover is `masterGamePopover`'s trigger: a button named with the game, focus into the popover, Escape or Tab out back to the cover. The custom game and the empty slot are plain text. Looks the same |
| 8 | Publisher: cover art view | The slots' text had four 2px black blurs | The 1px black outline (`.outlined-text`), crisper on the light slot colours |
| 8 | Publisher | The Projected Points popover rendered inside its column heading, so its title was the heading's black text on the popover's dark grey (Steve) | At the end of the page, as the game popovers are: a white title |
| 9 | League History | Blank while it loaded, and blank if a load failed (items 1 and 7); the sections appeared one by one as their loads landed | A spinner until all four loads are in; a failed load shows the League page's "Something went wrong with this league" message |
| 9 | League History | Deleting a manager's message went uncaught and could be sent twice (items 1 and 4) | A failure shows in an alert above the messages; Delete is disabled while it runs |
| 9 | League History | Each message's date was an h5 under the h2; every Delete button was named "Delete" | An h3 at the same size; each Delete is named with its message's date, as hidden text. Looks the same |
| 9 | League History, Active Trades: trades | A failed trade action (accept, reject, rescind, execute, vote) showed in a plain box under an "Error!" heading, not announced (item 3) | An announced alert of the message alone |
| 9 | League History, Active Trades: trades | A rule made all the trade's text white, so its info and warning alerts had white text on light blue and yellow | The alerts' black text, as everywhere since phase C; the rest in the body colour |
| 9 | League History, Active Trades: trades | The games and budget each side receives, and the action log, were divs starting with a typed "•"; "Player: name" was a heading; "Message from ..." a label for nothing (item 12); the voting guidance bare text around a list | Lists with real bullets; Player a description list line, at body size with the label bold; the message a description list entry; the guidance in paragraphs. The publishers, Action Log and Votes are h3s under League History's h2, at the sizes they had |
| 9 | League History, Active Trades: trades | The two sides stayed side by side on a phone, so names wrapped in narrow columns; Action Log sat 5px under the last game box | The sides stack below md (Steve); each side's list has a list's space under it |
| 9 | League History, Action Processing Dry Run: bid and drop results | Sorting by Game or Conditional Drop ordered the rows by the game's id, since the column held the whole object, so the order looked random | Sorted by the game's name |
| 9 | League All-Time Stats | A private league showed "Failed to load league all time stats." to someone outside it: the page's permission message was never set. Blank while it loaded; another league's stats stayed up while the next loaded (item 6) | The permission message, as League History shows; a spinner while it loads; a new league clears the old one's stats first |
| 9 | League All-Time Stats: hall of fame | Each list's games were bare divs | A list, so a screen reader hears how many games each has. Looks the same |
| 9 | League All-Time Stats: hall of fame | Each cover was a link to nowhere with its own copy of the game popover, without family 1's keyboard handling; its alt was "Cover Image" | The cover is `masterGamePopover`'s trigger: a button named with the game, focus into the popover, Escape or Tab out back to the cover. The stat lines are a description list. Looks the same |
| 9 | League All-Time Stats: hall of fame | The games' text had four 2px black blurs | The 1px black outline (`.outlined-text`), as on the Publisher's cover art |
| 10a | League standings, FAQ, Discord Bot | Links within the page were `router-link`s, which vue-router marks `aria-current="page"` when they lead to the current route, hash ignored; so a screen reader heard "current page" on every publisher in the standings, all of FAQ's contents and all of Discord Bot's commands list (Wikipedia's contents, plain links, say nothing of the kind) | Plain `<a href="#...">` links; the browser jumps, and vue-router follows the hash |
| 10a | Discord Bot | The setup steps' How To Use The Bot, League Updates and Game News links opened the commands, then changed the URL to `/discord-bothow-to-use`, which a reload made Not Found: vue-router 4 doesn't add a hash's `#` as 3 did. Opening the page at a command's hash pushed the same address again, which vue-router ignores. The first click from the top stopped short, since the scroll ran on a timer while the commands were still opening | One watch on the hash opens the commands when it points inside them, and scrolls when they've finished opening (`collapseCard` emits `shown`); for a link, a reload, Back and a pasted URL alike |
| 10a | League standings, during a draft | The Auto Draft badges were white text on the light blue, below 4.5:1 | Black text, as on the other light colours |
| 10a | League standings, for the manager | Every Rescind Invite button had the same name | Each also names its invite, as hidden text |
| 10a | League page: bid countdown, while bids process | "Bids are processing as we speak" was an h3 after Upcoming Releases' h2, so it read as a part of that section; the text after it was bare | A bold line at the countdown's 20px (it was about 24px), with the text in a paragraph under it |
| 10a | League page: draft readiness banner | It and the overdue reminder were `role="alert"`, so a screen reader broke off for them as the page loaded, though they only describe the league's state (item 3) | Plain alerts |
| 10a | League page: draft readiness banner, not ready | "This year is not active yet!" was an h2 and "The next draft — ... — isn't ready to start yet." an h4: headings of different levels for the same line of the same box, the h4 under "League Manager:"'s h4 | A bold line at 20px, as the bid countdown's: smaller than the h2 (about 32px), a little smaller than the h4 |
| 10a | League page: draft readiness banner, for the manager | "There is no scheduled date set for this draft" never showed: it was inside the banner's own condition, which is false in exactly the case it's for (a later draft, no date, not coming up) | Shown on its own condition (Steve), and not during another draft |
| 10a | League page: draft readiness banner, ready | Start Drafting! sat 8px in from the text above it; for a player, the ready message was bare text, with 8px above the scheduled line where paragraphs have 16px | The button lines up with the text; the message is a paragraph |
| 10a | League page: draft status, paused, for the manager | Resume Draft sat a space after the sentence, as a lone button after text did before `.button-row` | `ms-2`, as `.button-row`'s pattern has a lone button after text: 8px further from the sentence |
| 10a | League page: publishers' game tables and their switches | A `container-fluid` inside the page's column set them 12px in from each side of the standings and the sections above | The column's width, lined up with the standings |
| 10a | League page: special auctions | Both dates read "Invalid DateTime": the end time was reformatted to `yyyy-MM-dd HH:mm:ss` before going to formatters that read ISO. On `main` too, so in production | The end time goes to the formatters as it comes from the server |
| 10a | League page: special auctions | Each auction was a `b-alert` of fixed copy: announced as the page loaded, and a Tab stop (item 3) | A plain alert |
| 10a | League page: special auctions, locked | "This auction is now locked, and will process shortly." was an h3, the text after it bare | A bold 20px line, as the bid countdown's, with the text in a paragraph under it |
| 10a | League page: special auctions | Every auction's Place Bid button had the same name | Each also names its game, as hidden text |
| 10a | League page: this week's bids | "There are no games being bid upon this week." and the hidden counter pick warning were `role="alert"`, though they describe the week's state (item 3) | Plain alerts |
| 10a | League page: this week's bids | A screen reader read a counter pick bid's badge as "CPK" | "Counter Pick Bid", its popover's title, as the slot badges do; the warning's own badge is hidden from screen readers, since its sentence says it |
| 10a | League and Publisher game tables: an empty counter pick's Warning! and an ineligible game's popovers | They rendered inside their cell, so their titles took its text colour: the empty slot's grey `.game-status`, and the ineligible row's black `table-warning` text, on the popover's dark grey (Steve) | At the end of the page, as the Projected Points popover is: white titles |
| 10a | League and Publisher game tables: an empty counter pick's Warning! | Light grey (`#b1b1b1`) italic at 13px: 7.4:1, so it passed, but it read as borderline (Steve) | The table's white, still italic |
| 10a | League page: a failing bid's, and a Flex slot's, popovers; Royale Publisher: an ineligible game's | Rendered in place, so they took the text around them: the Flex slot's the badge's outline and 13px, Royale's the italic of "Ineligible" | At the end of the page, as the others are |
| 10a | League page: publishers' game tables | Each publisher's card was a bare `div`, its name a `div`, so a screen reader couldn't jump between publishers; the player and the stats were loose text; every link read "Details"; the total was a plain cell; each row carried a stray `minimal="true"` | A section headed by the publisher's name (an `h2`, at its old size); "Player:" and the stats are description lists (label first for a screen reader, the value still on top on screen); each Details link also names its publisher, as hidden text; the total's label is a row header, as on the Publisher page. Looks the same: the Player line is 1px narrower |
| 10b | League page: the sidebar | Its 48 modal actions were list items that opened their modals on a click: no keyboard, no Tab stop, and a screen reader heard text, not buttons (item 13). Its group headings were h4s under an h2, the player's name an h5 | Buttons that look as the items did (`.link-button`), in the same list items; the group headings are h2s at an h4's size, the player's name a paragraph at an h5's. Looks the same |
| 10b | Every `.link-button`: the sidebar, game names, Royale's advertising budget | Changed colour on hover but didn't underline, as links do (the sidebar's old items did) | Underlined on hover |
| 10b | League page, for anyone but the manager | All 29 manager modals were rendered, hidden, on every visit (53 modals in all) | Only the manager's page renders them: 24 for a player |
| 10b | League page: Enable Royale | A link to `#` that created the league's Royale group and then went to it, so a double click could send twice, and it offered "open in new tab" for the same page (items 4 and 13) | A `.link-button`, disabled while its request runs; it looks the same. Disabled link-buttons fade to 0.65, like disabled buttons |
| 10b | League page: the copy-ID icon | A clickable icon inside the `h1`: no keyboard, no name, its popover on hover only, and its popover's title joined the heading's name ("… Copy League ID to Clipboard") (item 13) | A button beside the heading, named "Copy League ID to Clipboard" as hidden text; focus opens its popover. Both sit inline in a line with the heading's size, so the icon still follows the name's last word when it wraps. Looks the same |
| 10b | League page, and any page with links within it | Every route change set the tab title from the route, a hash's included, so jumping from the standings to a publisher, or Back from there, turned the league's name into "League" | The router sets the title only when the path changes; a jump within the page keeps the title the page set |
| 10b | League page: the header | The year select had no name (axe `select-name`); "League Manager:" was an h4 holding a value, "Followers:" a label for nothing, "Part of Conference:" loose text, and the league's name under a year name an h4 subtitle (items 11 and 12) | A hidden "Year" label; the three lines are description lists and the subtitle a paragraph, each keeping its look |
| 10b | League page: notices | The load error was an unannounced div; "You do not have permission", the inactive, private, under review and winner notices were `role="alert"` of fixed copy (the private one `role="info"`, which isn't a role); the manager's message was a `b-alert`, so a Tab stop announced on every load, its title an h5 (item 3) | The load error a `b-alert`; the rest plain alerts; the manager's message a plain dismissible alert with Bootstrap's close button, disabled while it dismisses, and its title a paragraph with the h5's look. Looks the same |
| 10b | League page: trade notices | View Trades sat a space after the sentence | `ms-2`, a lone button after text |
| 10b | League page: live draft updates | Every start of the SignalR connection opened a new one without closing the last: changing league or year, and Start Draft, left old connections refreshing the store, and leaving the page kept them, since nothing stopped them and closing restarted them. After an automatic reconnect the connection never subscribed to the league again, so updates stopped | One connection at a time, stopped when the page goes or starts another; it subscribes again after a reconnect; only a connection the page still holds restarts when it closes |
