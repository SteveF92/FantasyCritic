# Client refresh: the page pass

Step 11 of [client-refresh-plan.md](client-refresh-plan.md), Phase D: every page, family by family. It has its
own plan because it's the longest step, and because each family will settle things the later ones should
follow. Those go in [Patterns](#patterns), and every visible change goes in
[Found along the way](#found-along-the-way).

Done (2026-12-07): every family. The closing UI tests and screenshot compare for 10e and families 11 to 13 were run together, in
the [final review](vue3-final-review.md).
When it started (2026-12-01), the phases before it were done: the page column is in `App.vue`, `useRequest`,
`loadingSpinner` and `gameSearchBox` exist, the global CSS is Bootstrap 5's with the site's look on top, colour
contrast is settled, and the app-wide sweeps (`<br>`, dead classes, responsive tables) are done.

The notes under each family were gathered from the earlier steps and the scans before the pass started. Check
each one still holds when the family starts; some will have been fixed in passing.

## How a family goes

A family is a step: built, tested, committed and reviewed before the next. The League page is five.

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
  show, and lists the places at the end of the turn. Three exceptions (2026-12-05), which Claude writes itself and
  also lists: a Title Case label that only names what the page already names (the field's heading, a column the
  table shows, the plain noun for a control's values, like "Year"), never a button, link, action phrase or alt
  text; a `makeRequest` fallback of the form "Something went wrong when ..."; and the screen-reader name of a
  control with no visible words (an icon-only button, an untitled dialog), made from words the page shows, which
  Steve said don't meet his bar for site copy (10c, "Show Sidebar" after "Hide Sidebar"). When in doubt, the
  marker.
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
  `specialGameSlotSelector` were first, and Master Game Change Request's OpenCritic warning the last.
- **A line between boxes or sections is `.topic-break`** (Steve, 2026-12-04): on the element that starts the next
  part, it draws an `<hr>`'s line in the gap above it, from the `$hr-*` variables in `_bootstrap-overrides.scss`.
  Where the parts are elements of their own (wells, sections, a field's block), their edges already mark the break,
  so a screen reader needn't be told of a separator as well. The line under a page's title is
  `.page-header`'s. Create League was first. The static pages followed (2026-12-06), and on a `.row` the line stops at
  its columns' content.
- **A page opens with `<header class="page-header">`** (Steve, 2026-12-06), which draws the line under it, from
  `_bootstrap-overrides.scss`. In it, the `h1`, then any controls (a year select, buttons), which sit at the other end
  of the row, or under the title where they don't fit. A back link or a second name goes in a `<div>` with the `h1`;
  other lines are full-width rows after the controls. Text that introduces the page goes below the header. A page whose
  header is a design of its own goes without the class. Contact was first; [family 13](#13-page-headers) has them all.
- **A page header says what the page is, chooses what it shows, or leads somewhere** (Steve, 2026-12-06). What works on
  one part of the page goes with that part, and a download of everything goes at the page's end. The way back is a
  link under the title, `<span aria-hidden="true">←</span> Back to ...`, never a button. Conference's Enable Royale
  stays in its header (Steve).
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
  10a did the rest, so every `b-popover` on the site has it. One that takes the focus goes at the end of the modal it's
  in, if it's in one (2026-12-06): a modal keeps the focus within itself. `masterGamePopover` does.
- **A button that looks like a link is a `.link-button`** (Steve, 2026-12-04): a `<button type="button">` with the
  class from `_site.scss`, no box and the link colours. Not `fake-link`, which on a button keeps the browser's box,
  nor `btn-link`, which the site's `.btn` rules make bold and uppercase. `masterGamePopover`'s trigger was first.
  It underlines on hover, as links do, and fades when disabled, as buttons do (2026-12-05). A click that creates
  something and then goes to it is a button, not a link, even though it ends on a new page (Enable Royale).
- **A list of actions is a list of buttons and links** (2026-12-05): each `<li>` holds a `.link-button` that opens
  its modal (`v-b-modal` on the button) or a `router-link` that goes somewhere, never a clickable `li` with
  `fake-link`. The League page's old sidebar was first (10c has since replaced it with `generic/sidebarItem`
  buttons and links). Nothing uses `fake-link` since families 11 and 12, though its rules are still in `_site.scss`.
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
- **A table too wide for a phone is a `.card-table`** (2026-12-06), from `_site.scss`, after Watchlist's: below `md` each
  row is a card, its cells lines with the heading they lost from their `data-label`, and the `card-table-title` cell the
  card's name. A `.button-row` in it shares the card's width. For a table with many columns that people act on; one to
  compare down a column can scroll. Pending Bids was first, then Watchlist.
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
- **Floats beside a responsive table** needed the global `.table-responsive { width: 100% }` rule. The last, Pending
  Bids' checkbox, is in a row above the table now, as the royale group standings' quarter picker is, so the rule is gone.
- **Large modals on small screens** (Steve, 2026-12-05). The League page has 26 `lg` and `xl` modals, which on a
  phone are a full-width box over a page that scrolls. Started 2026-12-06 with Royale's Purchase Game, which settled
  the breakpoint: `fullscreen="md"`, set on each modal. What's done and what's left is in
  [known-issues/large-modals-on-small-screens.md](known-issues/large-modals-on-small-screens.md). The League page's
  are decided case by case as 10d and 10e reach each one (Steve), from the ideas below.
  - **Full screen below a breakpoint** for a modal with a game search, a results table or a long form: BModal's
    `fullscreen` takes a breakpoint and gives Bootstrap's `modal-fullscreen-{bp}-down`, so the header and footer
    stay put while the body scrolls. Set on each such modal, not in `BApp`'s defaults: a short confirmation, or one
    opened over another (cancelling a bid), stays a box. The breakpoint is `md`.
  - **A drawer from the right** (`BOffcanvas placement="end"`) may suit a panel you'd read beside the page:
    the eligibility and tag overrides, Draft Schedule, Active Trades, My Current Bids and Drops. Each is a
    conversion: an offcanvas has no `ok-title`, `ok-disabled` or `@ok`, so the footer becomes a slot with its own
    buttons, and the trigger changes. `@show` still fires, so the `initialize` and `clearData` hooks keep working.
  - **Drawers from the bottom: reconsider.** Bootstrap's is a fixed-height panel with no drag or snap points, which
    is why this said no. The League sidebar's phone sheet (10c step 6, Steve's call) shows it can be sized to its
    contents and closed by a swipe on its header, so a bottom sheet is back on the table for a modal on a phone. Still
    no component that switches between a modal and a drawer by width: that's two code paths for every dialog.
  - **Some may be pages rather than dialogs**, Watchlist among them. Decided as each is reached.
  - **Earlier families:** Royale's Purchase Game (family 6) is the only modal done so far that justifies full
    screen: a search, a results table, then the chosen game. It went first, and is full screen below `md`. League
    Options (family 7, `xl`) is too, since 10d (Steve, 2026-12-06). The rest are short forms and confirmations: Royale's name, icon, slogan, sell, budget, invite
    links, Create Publisher and Create Royale Group. Conference's (family 11) and the Admin Console's Grant Super
    Drops (family 12) are on the shared modal too.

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
from BVN's offcanvas and our own CSS. Three steps were planned; it took eleven, each committed and reviewed alone,
steps 4 on added as Steve saw each one working. Done 2026-12-06; its tests and what it leaves for later are at
[the end](#10cs-close).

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

   Done (2026-12-05). The toggle sits in `leagueActions`, where the column was, so below `lg` the standings follow
   it. What it found:
   - b-offcanvas gives its element `role="dialog"` and `aria-modal="true"` even in place, which would tell a screen
     reader the rest of the page is inert. Its `@breakpoint` event says which it is, and the page drops both in
     place (attributes passed to it win). As a drawer it's labelled by the toggle. Its header is our close button
     alone: the default header's title would be an empty `h5`.
   - Closing on an action: a capture-phase click on the drawer closes it before the action's own click opens the
     modal. Focus goes into the modal, one backdrop shows, and closing the modal returns focus to the toggle (the
     drawer's focus trap hands it back). A link closes it before leaving, so the page isn't left scroll-locked.
     Escape and the close button return focus to the toggle too. Opening it on a phone and widening the window puts
     it back in place, with no backdrop or lock.
   - From `lg` up, the offcanvas body is a flex row whose items don't grow, so `.league-actions` takes
     `flex-grow: 1`.
   - Draft Game was already safe: `draftStatusHeader` shows Draft Game (or Draft Counter Pick) as a button when
     it's your turn.
   - The screenshot tool finds modals through visible openers, and below `lg` the actions aren't rendered until
     the drawer opens. The toggle has `aria-haspopup="dialog"`, and the tool's toggles now include it, as they
     did dropdown menus.
2. **Collapsible on the desktop.** A sidebar layout in `components/generic/`: an aside beside the content, a toggle
   button, and the collapsed state kept in localStorage. Collapsed, it slides fully away (Nuxt's default
   `offcanvas` mode), not to an icon rail, which would need an icon for each of the 40 actions.
   - Collapsed, the publishers take the full width and should go two to a row, which answers the empty space.
     Their columns are set by the screen's width today (`col-lg-12` means one per row at 992 to 1199px even with
     the room), so they need to follow the space they have: a grid that fits as many as the width allows, or a
     container query.

   Done (2026-12-05):
   - `generic/sidebarLayout` holds step 1's offcanvas, its close-on-action and its dialog fixes, so `leagueActions`
     is only the list again. One toggle above both columns: below `lg` it opens the drawer (and has
     `aria-haspopup="dialog"`, which the screenshot tool looks for), from `lg` up it collapses the sidebar
     (`aria-expanded`, no popup, so the tool leaves it alone). The page gives the toggle's text, still
     `STEVEWRITES`, and the localStorage key.
   - The modals moved out of `leagueActions` into `league/leagueActionModals`, which the page renders after the
     layout: inside the sidebar slot they'd be in the drawer, which isn't rendered while it's closed.
   - The sidebar's width is what the row gave `col-lg-4` and `col-xl-3`, with the same gutter, so the expanded
     page measures as before (at 1200px: actions 223px, content 717px, publishers 346px). Collapsed, it slides out
     to the left keeping its width, so the list doesn't rewrap on the way, and goes `visibility: hidden` at the end,
     out of the tab order. The row clips sideways with `overflow-x: clip`, not `hidden`, which would stop step 3's
     sticky.
   - The publishers are a grid of one column, two once the space is 700px: two had 717px beside the sidebar at
     1200px and one had 634px at 1199px, so the expanded desktop is unchanged. Collapsed at 1100px they're two at
     428px. A change Steve didn't ask for: from 900 to 991px, where the sidebar is a drawer, they're now two at
     about 345px, the width they have at 1200px.
   - The toggle is a new row above the sidebar on the desktop, pushing the page down by a button's height. Where
     it lives is for the redesign.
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

   Done (2026-12-05): the in-place offcanvas element itself is sticky, so no wrapper. At 1280×700 with the
   manager's list (1321px tall): it rests at 515px, holds 16px from the top from there down, 668px tall with 16px
   below it, scrolls on its own to its end, and leaves with the end of the content. When the list scrolls, its
   scrollbar takes the box's width on that side. Bootstrap's `scroll-behavior: smooth` is worth knowing when
   measuring with `scrollTo`.
4. **A real sidebar** (Steve, 2026-12-05, after seeing 1 to 3): it still didn't feel like a sidebar. It didn't hug
   the left side or run the full height up to the nav, and the yellow-bordered box should go so the list sits in
   the layout naturally. The only page with this layout, but worth trying in its best form. No tests until Steve
   says so.

   Done (2026-12-05):
   - The League page is `fullWidth`, and from `lg` up the layout reaches past main's 12px padding on both sides.
     The sidebar is a fixed 18rem strip in the card grey (`--bs-secondary-rgb`) down the window's left edge, from
     the nav to the footer. Steps 2's column widths are gone, so the expanded desktop no longer measures as before.
   - The page's header, alerts and the toggle moved into the content column, so the sidebar starts at the nav. The
     toggle is at the content's top, above the league's name, at every width.
   - The list is sticky at the window's top (`top: 0`, the window's height, its own thin scrollbar). On a short
     window its last items sit below the fold until the page has scrolled past the nav.
   - The content has 1.5rem each side and 1rem on top. `.main-content`'s 20px bottom margin moves inside the
     content (`:has(.sidebar-layout)` in `_site.scss`), so the strip meets the footer.
   - `leagueActions` lost its border, its padding and `bg-secondary`; the layout gives the surface and 1rem of
     padding. The drawer below `lg` takes the same grey.
   - At 1280px: text 312px from the left expanded, 24px collapsed, 24px from the right either way; collapsed, the
     publishers are two at 603px.
   - **The nav's colour** (Steve: match the top nav, or closer; experiment). Tried live at 1280px: the nav's `$dark`
     exactly; the same with 1px `rgba(255,255,255,0.1)` edges on the sidebar and under the nav; and a step lighter,
     `#1e2125`. The exact colour won: nav, sidebar and footer (also `$dark`) read as one frame round the page, and
     the background's texture stops at the sidebar's edge. The edges were barely visible and split the nav from the
     sidebar; the lighter step left a faint seam where they meet. The sidebar and the drawer are
     `rgb(var(--bs-dark-rgb))`.
5. **Collapse to a rail** (Steve, 2026-12-05): collapsed, the sidebar stays as a thin column with its buttons
   showing. So far the only one is the collapse button itself, which reads "Hide Sidebar" (Steve's) when expanded
   and is an icon alone when collapsed, so the desktop's `STEVEWRITES` button goes.

   Done (2026-12-05):
   - The collapse button is at the top of the sidebar, pinned with the list in a sticky column; the list below it
     scrolls on its own. Collapsed, the aside narrows (`flex-basis`, 0.2s) to 4rem: the 2.5rem button and 0.75rem
     either side. The column inside keeps its 18rem, clipped by the aside, so the list doesn't rewrap on the way,
     and goes `visibility: hidden`.
   - The icon: Font Awesome's sidebar icon is Pro, so `generic/sidebarIcon` draws one in SVG at Font Awesome's
     size: a window outline with its left panel filled while the sidebar is open, and a line where the panel would
     be while it's closed. It sits at the same spot in both states. The site's `svg { margin-right: 4px }` would
     have pushed it off centre, so it takes `margin-right: 0`.
   - The collapsed button still needs a name for screen readers, `aria-label="STEVEWRITES"` while collapsed. The
     expanded one is named by its text.
   - Below `lg` the drawer has its own button at the content's top, as before, with the new icon and the page's
     `STEVEWRITES` text; the collapse button is hidden there, the drawer button from `lg` up.
6. **On phones, a sheet from the bottom** (Steve, 2026-12-05). He didn't love the drawer button above the league's
   name and wanted it part of the layout, ideally opened by a swipe, with something to show a swipe is possible and a
   way in without a touch screen. A first try, a strip down the left edge with a grip that a swipe from it opened, was
   stopped before it was committed: Steve could tell a bottom drawer would be much better. A swipe in from the left
   edge is also the browser's back gesture on iOS Safari and Android's gesture navigation, so the OS could have taken
   it and left the page.

   Done (2026-12-05):
   - Below `lg` the drawer opens from the bottom (`placement="bottom"`; in place from `lg` up, where placement doesn't
     matter). It's as tall as its list up to 85% of the window, the list scrolling inside, in the nav's colour.
   - The way in is a bar in the nav's colour across the window's bottom, 2rem tall with a grip, the last thing in the
     layout and `position: sticky; bottom: 0`. It stays at the window's bottom while the page is in view and rests on
     the footer at its end, so it covers nothing there. `.main-content`'s bottom margin now goes at every width, the
     content keeping 20px instead. The bar is a button: a tap, a click or Enter opens the sheet, and so does a swipe up
     of 40px that starts on it (`touch-action: none`, so it doesn't scroll the page). Its name is the page's
     `STEVEWRITES`, as the drawer button's was.
   - The sheet's header is a grip centred over the close button at the right. A swipe down of 40px that starts on the
     header closes it, as do the close button, a tap on the backdrop and Escape. A mostly sideways swipe does neither.
   - Checked at 375px with synthetic touches: up on the bar opens, down on the header closes, sideways leaves it. An
     action in the sheet closes it and opens its modal, focus goes into the modal once the sheet has gone, and back to
     the bar after. Not tried on a real phone.
   - Names (Steve: these spots don't meet his bar for site copy): the collapsed rail button and the phone bar are
     "Show Sidebar", after his "Hide Sidebar", and the sheet is a dialog named "Sidebar". The layout owns them, so the
     page's `drawer-button-label` prop went. b-offcanvas's default `aria-labelledby` points at a title our header
     doesn't render, and outranks `aria-label`, so it's cleared.

7. **Top actions** (Steve, 2026-12-05): a league-aware function returns the page's "top actions" in priority order,
   and the desktop rail and the phone bar each show as many from the front as they fit, as buttons that work without
   opening the sidebar. The phone's looks like a classic app bottom bar. Its rightmost button always opens the sheet,
   as the rail's top one opens the sidebar. An action is an icon, short text, hover text and what it does. The first
   two set the pattern:
   - **My Publisher:** the publisher's icon, or Font Awesome's `user` if it has none (or an invalid one); a link to
     the publisher's page; whenever the user has a publisher.
   - **Place Bid:** `dollar-sign`; opens the bid modal; whenever the sidebar offers Make a Bid (a publisher, the year
     not finished, `biddingAllowed`).

   Done (2026-12-05):
   - `generic/sidebarAction.ts` is the shape: a `key`, an icon (a Font Awesome name, an emoji, or the sidebar's own
     icon), `text`, optional `hoverText`, and a route, a modal id or a click handler. `league/leagueTopActions.ts`'s
     `getLeagueTopActions(leagueStore)` builds the League page's list, which the page passes to `sidebarLayout` as
     `actions`. The layout knows nothing of leagues.
   - `generic/sidebarActionButton` draws one, as a `router-link` or a button, in the rail (a row with its text, or the
     icon alone, 40px square, centred under the toggle's icon) or the bar (icon over text). Hover text is a BVN
     tooltip on hover and focus, mounted on the body (`.body`): mounted beside the button it adds an empty span, and a
     gap, to the flex stack. No hover text, no tooltip. Icon-only, the text is the button's `aria-label`.
   - The rail shows every action under the toggle while expanded, and as many as the window's height fits while
     collapsed. The bar shows as many as fit at 4.5rem each, less one for the button that opens the sheet: four at
     375px. The bar replaces step 6's handle: same sticky place and grip, swipe up still opens the sheet.
   - Hover text reuses the sidebar's own wording: My Publisher's is "My Publisher Details", Place Bid's "Make a Bid".
     The bar's last button reads `STEVEWRITES`.
   - Checked at 375px (the bar's three buttons; Place Bid opens the bid modal, the last opens the sheet) and 1280px
     (expanded and collapsed; Make a Bid shows on hover). A publisher with an emoji icon wasn't in the data I used.
   - Then (Steve): the bar's last button isn't a sidebar, so not the sidebar icon, and the bar loses its grip. It's
     Font Awesome's `chevron-up`, the way the sheet comes, beside Steve's "Expand". Not the hamburger: on a phone
     the site nav's toggle is already one, top right, and two that open different menus confuse. Nor the ellipsis,
     iOS's More tab, which fits "more" better than "Expand". Kept the button itself: a last-place overflow tab is
     the usual bar (iOS's More tab, the Menu or profile tab in most apps), and without it there'd be no way into the
     sheet without a touch screen. Swipe up on the bar still opens it. The sheet keeps its own grip.
   - Then (Steve): no top actions in the expanded sidebar; it's a work item of its own. The rail shows them only
     while collapsed, as icons.
   - Then (Steve, 2026-12-06): the rail and the bar get separate lists, `getLeagueSideActions` and
     `getLeagueBottomActions` in `utilities/leagueTopActions.ts` (the type moved to `types/sidebarAction.ts`). Each
     action is built by its own getter from only what it shows, and the lists pick them by the year's phase
     (pre-draft, drafting, in season, finished) and the user's role. An action can be disabled (focusable for its
     tooltip, nothing to do) or highlighted green, and its icon can be layered Font Awesome icons (with masks for a
     cut-out badge) or an image of our own painted in the icon colour. All-Time Stats and View Royale Group moved from
     the page header into the rail and the sidebar.

8. **The expanded sidebar grows from the rail** (Steve, 2026-12-06). Expanding the sidebar doesn't swap the rail for
   another list: the rail's own buttons stay where they are and gain their text to the right of their icons, as the
   toggle gains "Hide Sidebar". Expanded, every side action shows, and the actions and everything below them scroll
   together when they're taller than the window; collapsed, the rail still shows as many as fit. Until step 10 the old
   list stays below the actions, so some show twice for now.

   Done (2026-12-06): `sidebarLayout` gives the rail every side action while open, with their text, each stretched
   across the sidebar; collapsed, as many as fit, icons only. The actions and the list share one scroll area
   (`.sidebar-rail-scroll`); collapsed, the list is `display: none` at once, so the rail has nothing to scroll. The
   toggle is 2.5rem tall either way and doesn't shrink: it was 30px collapsed and 38px open (squeezed by the list),
   which moved the actions 8px. A button whose text is showing has no tooltip when its hover text is the same. Long
   text wraps. Checked on the in-season seeded league: no movement of the actions or the page while opening or
   closing (slowed to 4s), and the phone's sheet still opens with the old list.

9. **An inventory of the old sidebar, and a check that nothing is lost.** Every entry the old sidebar
   (`leagueActions.vue`) can show gets a row in a table here: its text, its condition, what it opens (a modal id or a
   route), and its new home (a top action's key, a group in step 10's section, or dropped because Steve says so). That
   includes what isn't a button: the publisher's icon and names at the top, the "(Pause Draft First)" notes, and the
   entries whose text changes with state (My Publisher Details / Move Games, Pause / Resume Draft, Enable / Disable
   Editing Finished Year). Each entry not already a top action gets a `SidebarAction` getter like theirs, keyed the
   same way, with the old text and a placeholder icon until Steve picks one.

   The check is a snippet, kept here rather than shipped, run in the browser's console on the League page with the
   sidebar expanded. It collects what the old list offers (each button's `aria-controls`, the modal it opens, and each
   link's `href`) and what the new sidebar offers (the rail and step 10's section), and lists anything the old one has
   and the new one doesn't. It's run on every state link from the seeded leagues and the snapshot, as the manager and
   as a player, and the old list goes only when every run comes back empty.

   Then (Steve, 2026-12-06): done together, a piece at a time, with **the old component's code as the checklist**
   rather than a table. Once a piece of `leagueActions.vue` is accounted for in every state, it's deleted from there,
   so what's left is what's still to do. The phone is set aside for now: its sheet is still `leagueActions.vue`, so
   it loses each piece as it goes, until the phone pass. Gone so far, and so missing from the phone's sheet:
   - **The publisher's icon, publisher name and player name** at the top. The icon was already My Publisher's, and
     its hover text is now "Publisher Details for" the publisher's name (Steve's words). Its text stays "My
     Publisher": as the text, the name was the one label we don't control, and a long one wrapped to three lines;
     and "My Publisher" says where it goes. The player's name isn't in the sidebar any more; it's on the page, in the
     standings and the publisher's card.
   - **All-Time League Stats and View Royale Group.** In season and after, the rail now has them for anyone who can
     see the league, not just its players: a visitor, or a manager who doesn't play, gets those two alone.
   - **Public Actions** (Steve, 2026-12-06): League History, League Options and Draft Schedule (with two drafts or
     more) end every phase's side list, for anyone who can see the league, followed by an **Overrides** group that
     opens and closes: Eligibility Overrides (`gavel`) and Tag Overrides (`scale-balanced`), their hover text the old
     "See ..." wording. A group is a `SidebarActionGroup` in the side list (which is now `SidebarItem[]`):
     `generic/sidebarActionGroup` draws it in the open sidebar as a row of text with no icon, lined up with the
     actions' text, and a chevron, closed to start. The collapsed rail leaves groups out. On a phone, a visitor's sheet
     is now empty.

   Then (Steve, 2026-12-06): dividers between sections, with no labels. The side list is three sections in every
   phase (`SidebarItem[][]`, the layout's `sideSections`): My Publisher with All-Time Stats and the Royale group, the
   phase's own actions, then the public ones and Overrides. The layout puts an `hr` between sections that have
   anything in them, across the sidebar, or 2.5rem in the collapsed rail, where its height counts towards what fits
   and the rail never ends on one.

   Then (Steve): All-Time Stats and View Royale Group show in every phase, before and during drafts too, rather than
   leave My Publisher alone above a divider there. Simpler, and there's room.

   Then (Steve): for the manager of a league with no Royale group, View Royale Group's place is **Enable Royale**,
   with the same icon, and the page header no longer has it (or the links row it sat in). The page gives the side
   list a `LeagueRoyale`: the group's link, a way to enable one and whether that's under way (the action is disabled
   meanwhile, as the header button was), or neither.
   - **Publisher Details** (Steve, 2026-12-06). My Publisher Details is My Publisher; its "/ Move Games" wording,
     with special slots, is gone, and Steve is noting a clearer way to show how to move games. The three Change
     Publisher entries are a **Publisher Settings** group at the end of the phase's section, in every phase, whenever
     you have a publisher: Change Publisher Name (`pen`), and for Plus users Change Publisher Icon (`icons`) and Change
     Publisher Slogan (`bullhorn`). The page passes `isPlusUser` to the side list. Player Actions in the old sidebar
     now shows only while the year isn't finished, as nothing else is left in it after.

   Then (Steve, 2026-12-06): **the sidebar is markup**, not arrays. Built from functions, the sections, groups and
   dividers were hidden in `if`s by phase, which is how a manager's Publisher Settings ended up in one section with the
   draft controls; and the generic layout had grown a small renderer for them. Now `league/leagueSidebar.vue` reads top
   to bottom like the old list, each condition beside its item, and sits in the layout's `sidebar` slot, so the same
   markup is the open sidebar, the collapsed rail and the phone's sheet (which gets back everything moved so far). It
   was switched as it stood, sections and order unchanged and checked state by state; regrouping by purpose comes next.
   - `utilities/leagueSidebarActions.ts` (was `leagueTopActions.ts`) keeps each action's getter, gathered in a
     `leagueSidebarActions` catalog the markup calls, so an action's icon and text still live in one place. The
     phone's bar keeps its priority lists there, `getLeagueBottomActions`.
   - `generic/sidebarSection` holds a run of items; a line divides each section with anything in it from the one
     before (CSS alone: an empty section, all `v-if`s false, draws nothing). `generic/sidebarItem` is one action, its
     text hidden in the rail. `generic/sidebarActionGroup` takes its items as markup, and hides in the rail.
   - `sidebarLayout` provides whether its sidebar is drawn as the rail (`utilities/sidebarRailOnly.ts`): collapsed
     and in place, so never on a phone. Anything else with `sidebar-open-only` hides in the rail; the old list sits in
     one until it's empty (gone with it in step 10).
   - The collapsed rail no longer counts what fits: it scrolls instead, by wheel or touch, with no scrollbar. The first
     icons still show first.

10. **The detailed actions** (Steve, 2026-12-06). Below the top actions, a section with everything else from the old
    sidebar, in groups, perhaps collapsible ones; to be tried out. It leaves out whatever the rail is already showing,
    so nothing shows twice. Once step 9's check passes everywhere, the old list and `leagueActions.vue` go.

    Then (Steve, 2026-12-06): the old sidebar's groups were right; the new one puts what's used most above the
    dividers and the rest in groups at the bottom. Each action shows in one place at a time. Six sections:
    1. You: My Publisher, All-Time League Stats, the Royale group.
    2. Playing, for a player while the year is live, with no phase branches: each action's own condition places it
       (bids, trades and drops need the first draft done and no draft running). Draft Game / Draft Counter Pick during a
       draft, the same for a manager as any player (disabled off their turn); Watchlist; the bids, trades and drops,
       with **Use a Super Drop** after Drop a Game while you have one; Set Auto Draft while a draft is pending or
       running. Then Publisher Settings.
    3. The draft controls, for the manager while drafting: Draft Game for Next Player (always here now, disabled while
       paused), Pause / Resume, Undo, Skip, Reset, Edit Player Auto Draft.
    4. What the manager uses most. Before the draft: Invite a Player, Edit Draft Order, Manage Drafts. Always: Change
       Year-Specific Options (year live), **Change General League Options**. Before the draft: Manage Active Players,
       Edit Player Auto Draft. Then **Special Auctions** (after the first draft, year live) and **Start New Year**
       (while a year is open for play that the league hasn't started).
    5. The league: League History, League Options, Draft Schedule, and for anyone but the manager the Overrides group.
    6. The rest of the manager's actions, in groups under the old sidebar's headings, less whatever an earlier section
       shows. **League Management**: Post new Message to League, Manage Drafts and Edit Draft Order once play starts,
       Promote new League Manager, Enable / Disable Editing Finished Year. **Player Management**: Invite a Player once
       play starts, Create Publisher For User before, Edit Player Auto Draft for a pending draft in season, Edit
       Publishers, Add / Remove Publisher Game, Reassign a Publisher, Disconnect a Player, Remove a Publisher, Remove a
       Player From the League. **Override Actions**: Associate Unlinked Game, Score a Game Manually, Override "Will not
       Release", and Override Game Eligibility and Tags, which the manager now always gets in place of the public
       Overrides group (Steve: simpler).

    The new actions use the old sidebar's text and a placeholder icon until Steve picks one; the manager's two override
    modals take the public ones' `gavel` and `scale-balanced`. `leagueActions.vue` is gone, and with it the layout's
    `sidebar-open-only`. Checked state by state: in season and a finished year as the snapshot's manager, before the
    draft and during it as the seeded manager, and a player on their turn.

    Then (Steve, 2026-12-06): **groups have icons**, so the rail has a row for every row of the open sidebar and
    nothing moves as it opens. In the open sidebar a group's row is its icon, text and chevron, like an action's; in
    the rail it's the icon alone, with its text as the tooltip, and clicking it opens the sidebar with that group open,
    scrolled into view (open groups and wrapped text above can push it down). The layout provides the way to open it
    beside whether it's the rail. Icons: Publisher Settings `user-gear`, League Management `gear`, Player Management
    `users`; Overrides and Override Actions to come.

    Then (Steve): to keep a manager's sidebar from scrolling, Change General League Options and Change Year-Specific
    Options move into League Management, after Post new Message to League, in every phase. In season the manager's
    own section is Special Auctions alone (and Start New Year when there's one to start).

    Then (Steve): rows are 2.25rem, text 0.875rem and icons 1rem, so an in-season manager's list fits a 1080p window.
    Every action and group has an icon. League History and League Options join the top section, after the Royale
    group; Special Auctions moves into League Management, after Manage Drafts and Edit Draft Order. The manager's own
    section is left with the pre-draft setup and Start New Year, so in season it shows only when a year is open to
    start. Draft Schedule and the public Overrides group make up the league's section.

    Then (Steve): Start New Year goes to the very top, above My Publisher, whenever there's a year to start. The
    manager's own section is now just the pre-draft setup.

    Then (Steve): the player's own actions are a **Player Actions** group (`gamepad`) that starts open
    (`start-expanded`), with **My Publisher Settings** after it in the same section. In the rail an open group shows
    its icon and then its items' icons, row for row with the open sidebar, so the player's actions (the green Draft Game
    among them) stay in the rail; a closed group is its icon alone. Start New Year checks `openForCreation`, as the
    server does.

    Left over: `draftStatusHeader` told the manager to look "under 'Draft Management' in the sidebar", a heading
    that no longer exists (Steve has since dropped the heading from it). A beta tester can't see Start New Year for a year open only to beta users,
    which the server would offer. Not seen on screen, for want of test data: Start New Year, Use a Super Drop, Remove a
    Publisher, and Disable Editing Finished Year.

    Then (Steve): on a short page the sidebar runs down to the footer: the app's container is a flex column whose row,
    main, the League page's wrapper and the sidebar layout grow to fill it. And from lg up the **top nav is sticky**, on
    every page, so the sidebar doesn't move as the page scrolls. `topNavBar` measures itself into `--top-nav-height`;
    the rail sticks below it, `html`'s `scroll-padding-top` keeps jump links and `scrollIntoView` below it, the
    router's hash scrolling takes the same offset, and toasts sit under it. Below lg the nav scrolls away as before. The
    server-rendered Account pages keep their own layout.

11. **The phone's bar** (Steve, 2026-12-06). The sheet is already the new sidebar, since step 10's markup fills it.
    The bar is still fed by step 7's `getLeagueBottomActions`, phase branches in a function, the style the sidebar left.
    - The bar gets markup of its own, `league/leagueBottomBar.vue`, one block per situation, in the layout's new `bar`
      slot; `getLeagueBottomActions` and the layout's `bottomActions` prop go. The sidebar is organised by where each
      action lives; the bar by what matters to this person now, so they don't share markup. Icons and text still come
      from the `leagueSidebarActions` catalog, and the conditions from the store's getters.
    - At most four actions and Expand, at every width below `lg`, like a classic app bar: a tablet's items are wider,
      not more. The bar no longer measures itself. A situation lists its items in order; an item that doesn't apply
      lets the next move up, and past four they're hidden.
    - My Publisher is always at the far left when there is one (Steve). The situations, `*` when it applies:

      | Situation | Bar |
      |---|---|
      | Visitor (no publisher, not the manager), any phase | League History, League Options, All-Time Stats\*, Royale group\* |
      | Player, before the draft | My Publisher, Watchlist, Set Auto Draft, League Options |
      | Manager, before the draft | My Publisher, Watchlist, Invite a Player, Edit Draft Order\* or else Manage Drafts |
      | Player, drafting | My Publisher, Draft Game (green on their turn), Watchlist, Set Auto Draft |
      | Manager, drafting | My Publisher, Draft Game on their turn or else Draft Game for Next Player, Watchlist, Pause / Resume |
      | Player, in season | My Publisher, Place Bid, My Current Bids, Watchlist |
      | Manager who doesn't play, in season | Post Message, Change Year-Specific Options, League History, League Options |
      | Year finished | My Publisher, Start New Year\* (manager), League History, All-Time Stats\*, Royale group\* |

    - Alongside (Steve): an audit of the sidebar against the old `leagueActions.vue` as it was before step 9 took
      anything out (`e1e15fbcc^`) and the page header's links, entry by entry and condition by condition.

    Done (2026-12-06):
    - `league/leagueBottomBar.vue` is one `v-if` chain: visitor, year finished, drafting, before the draft, in season
      with a publisher, in season without. `generic/sidebarBarItem` is one action in the bar, as `sidebarItem` is in
      the sidebar. The layout's `bar` slot sits in a `display: contents` box whose fifth child on is hidden, so the
      cap is CSS and needs no counting. `getLeagueBottomActions` and its draft-pick chooser are gone; the bar's markup
      chooses between the manager's and the player's pick. `canStartNewYear` moved into the league store, shared by
      the sidebar and the bar.
    - The year-finished row can have five: a manager who plays, with a year to start, three years or more and a Royale
      group (or Enable Royale, in the group's place as in the sidebar) loses the Royale one.
    - Checked at 375px by stubbing the store on the seeded pre-draft league: every row above, the drafting rows on and
      off the user's turn (Draft Game green on it), a manager without a publisher drafting (Draft Game for Next
      Player, Pause Draft), and the five-item finished row. At 768px the same five, 149px each. A bar button opens its
      modal and Expand opens the sheet.
    - The audit: nothing is lost. Every entry and header link is in the sidebar under the same condition or a wider
      one, and every modal it opens is rendered for that role. The differences, all but one already Steve's calls:
      Draft Game / Draft Counter Pick show disabled off the user's turn; Undo and Skip show disabled with the "(Pause
      Draft First)" note as hover text; the publisher's name and player name and "/ Move Games" went; Start New Year
      shows only when a year is open for creation (beta-only years deferred). The one not decided: the manager's
      Override Game Eligibility and Override Game Tags, which replaced the public "See" ones for the manager, now show
      in a finished year too, where the old list hid them. Enable / Disable Editing Finished Year is in League
      Management under the old condition (first draft finished, year finished), seen by stubbing a finished year.

    Then (Steve, 2026-12-06): the bar has no Royale group (nor Enable Royale): in the finished year's row League
    Options takes its place, and the visitor's row, which already has League Options, just loses it. In a finished year
    everyone, the manager too, gets the public Overrides group with the "See" versions; the manager's Override Game
    Eligibility and Override Game Tags show only while the year is live, and the Override Actions group shows only
    while it has something in it (the year live, or finished and under review), as in the old list.

    Then (Steve, 2026-12-22): a manager's two are View League Options and Change League Options, and the bar never has
    both. The manager who doesn't play, in season, gets Post Message, Change League Options, League History, All-Time
    Stats\*.

    Then (Steve): opening a group in the phone's sheet closed the sheet, since any button or link in it closed it
    for step 1's close-on-action. Now a button that controls something inside the sheet (`aria-controls`, a group's
    content) and a disabled action leave it open. `aria-expanded` alone wouldn't do: BVN's `v-b-modal` puts it on every
    modal trigger. Checked at 375px: groups open and close in the sheet, an action closes it and opens its modal, a
    link closes it and leaves the page unlocked.

    Then (Steve): the bar rested on the footer at the page's end, in the same colour, so it read as the footer's first
    row. It's now `position: fixed` across the window's bottom, out of the page's flow, and slides down out of view
    (0.2s, then `visibility: hidden`, out of the tab order) once the layout's end, and so the footer's top, is in view;
    scrolling back up brings it back. A scroll or resize listener (one check per frame) and a ResizeObserver on the
    layout, for height changes with no scroll, decide. The content's end is never under it: by the time the end is in
    view, the bar is going. A page that shows its end before any scrolling keeps the bar, since nothing could bring it
    back; there it covers the footer's last row (about 52px). The League page is far taller than a phone, so that's a
    case for a future page that uses the layout. Checked at 375px: the bar at the top and just above the footer, gone
    once the footer's edge is in, back 400px up; a window taller than the page keeps it; a bar button opens its modal
    and a swipe up still opens the sheet.

12. **Where the sidebar starts** (Steve, 2026-12-06). Until the user has opened or collapsed it, it starts open if the
    window is large enough, and as the rail if not. After that, the state saved in localStorage decides at every width.

    Done (2026-12-06): large enough is 1200px (`xl`), so from 992 to 1199px it starts as the rail, where it used to
    start open. Only the toggle, or a group clicked in the rail, saves anything. It's decided as the page loads, so
    resizing the window doesn't open or collapse it.

    Then (Steve): the actions' hover text was the site's only Bootstrap tooltip, near-white in the dark theme. It's a
    popover now, like the rest of the site's, still on hover and focus, and closing as the mouse leaves the button.

##### 10c's close

Done (Steve, 2026-12-06): the sidebar and the phone's bar are finished, and Royale's Purchase Game proved full screen
modals on a phone. The League page's own modals get theirs case by case in 10d and 10e. Left for later:

- **Start New Year for a year open only to beta users** (step 10), deferred by Steve: it needs `openForBetaUsers`
  in `SupportedYearViewModel`.
- **Not seen on screen**, for want of test data: step 10's list.
- **Not tried on a real phone:** the sheet's swipes (step 6) were checked with synthetic touches.

Tested 2026-12-06:

- **UI tests:** all 190 pass. `Ui.SidebarAction` became `Ui.ClickSidebarActionAsync`, which finds
  an action within the sidebar and opens its group, or the collapsed sidebar, first; the tests use the actions' new
  text. Pause Draft is an action of its own, and the transfer test knows a manager by the League Management group.
  New: `RoyaleTests.PurchaseAGameOnAPhone`.
- **Screenshot compare** against `555bf2763`, the commit before 10c, all pages. The League captures change as
  expected. Their modals change only at their edges (the page behind shows through the border) and where the
  mouse rests after clicking an opener, which is now in the sidebar. Only in the base: Start New Year (the seeded
  data has no year to start) and, for the manager of a live year, the read-only Eligibility and Tag Overrides. Outside
  the League page: Purchase Game at 375 (full screen), the edges of two Admin Console modals at 1600, and the 29
  pixels or fewer that also differ when the tool compares a build with itself. Three fixes to the tool came
  first: it closes the sheet before going on, doesn't capture the sheet as a modal, and opens closed groups so it
  finds the modals in them. Under the compare's pinned clock that last needs its click stamped late for Vue (see
  `ExpandDisclosuresAsync`).
- **Accessibility:** clean on every League page capture, and on Purchase Game at both widths. On the League page
  axe finds only modals that 10d and 10e cover (`select-name` in the auto draft and counter pick bid forms, Reset
  Draft's unlabelled confirmation box, Current Bids' table at 375); elsewhere, only what families 11 and 12 already
  list.
- Unit tests, ConfigurationTests, Vitest, the type-check and formatting pass.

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

Revisited first (Steve, 2026-12-06): **League Options**, from family 7. It's full screen below `md`. Its sections
were a grid of rows, so a short section beside a tall one left a hole, and whether the league had a Drafts section
moved everything after it. They're two columns now, each its own stack, so every section keeps its place: Publisher
Composition, Drafts, Eligibility and Bidding (what a publisher can hold and how it gets games), then Game Dropping,
Trade and Other Options. In a modal with less than 600px of room it's one column in the same order. A long
value wraps as text after its label instead of moving to a line of its own.

That led to the shared modal, `generic/responsiveModal`, which Purchase Game uses too; what it does is in
[known-issues/large-modals-on-small-screens.md](known-issues/large-modals-on-small-screens.md). Tested 2026-12-06: all 192
UI tests pass, two of them new (`GoBackThroughPurchaseGameOnAPhone`, `LeagueOptionsOnAPhone`). The screenshot compare
against `921d1e323` changes only League Options, Purchase Game, the `lg` and `xl` modals at 800 (now 720px) and the edges
of two Admin Console modals. axe is clean on both modals. Not tried on a real phone.

Done, one at a time:

- **`bidGameForm`** (2026-12-06), with `possibleMasterGamesTable` and `searchSlotTypeBadge`, which the other game
  modals get too. It's on `responsiveModal`, the list one level and the chosen game the next, as Purchase Game; a
  special auction's has only the second. Checked in the browser at 375 and 1280 with a real bid, and with full slots, a
  flex slot, a minimum bid, an early access game and two special auctions stubbed.
- **`bidCounterPickForm`** (2026-12-06), with `possibleCounterPicksTable`, which Player Draft's counter pick form gets
  too. It chooses from that table in place of a dropdown of names, in Make a Bid's two steps, and closes after a bid, as
  it did. `responsiveModal` has a `hide()` for that. Checked in the browser at 375 and 1280: a bid the server refused,
  and with a placed bid, an unlinked game, full slots, closed bidding, an empty list and a failed load stubbed.
- **`currentBidsForm`** (2026-12-06), Pending Bids since Steve renamed it. Edit is a step of its own, and on a phone the
  bids are cards. Back on a phone closes the cancel confirmation over it first. Checked in the browser at 375, 800 and
  1280 with real bids reordered, edited and cancelled, and with an error, a full roster, a smaller budget and no bids
  stubbed.
- **`dropGameForm`** (2026-12-06). In the bid forms' two steps: it was one, with a dropdown, until Steve wanted the cover,
  which pushed the button off a phone's screen. The list is `droppableGamesTable`, which Super Drop a Game uses too.
  Checked in the browser at 375 and 1280 with a real request and real refusals, and as one step with a failed request and
  nothing to drop.
- **`superDropGameForm`** (2026-12-06). As Drop a Game, with a confirmation box like Pending Bids' (Steve). Checked in the
  browser at 375 and 1280 with a counter pick and an unlinked game stubbed, and as one step with two real super drops, a
  real refusal, a failed request and no games. That also put **Use a Super Drop** on screen in the sidebar for the first
  time. Neither the UI tests nor the compare covers it.
- **`currentDropsForm`** (2026-12-06), Pending Drops, as Pending Bids. Checked in the browser at 375 and 1280 with a real
  request cancelled, then made again in Drop a Game's two steps, and with a refusal stubbed.
- **`gameQueueForm`** (2026-12-06), Watchlist, in two steps at every size (Steve): the watchlist, then the search, which
  stays open to add several. Its order is changed as Pending Bids' is. The search is `leagueGameSearch`, pulled out of Make
  a Bid first. Checked in the browser at 375, 800 and 1280 with games really added, dragged into order, noted and removed
  and one really refused, and with a failed add, a failed note and another league's empty watchlist stubbed. Not tried
  with a finger.
- **`proposeTradeForm`** (2026-12-06). Each side of the trade is its games' covers (Steve), side by side on a phone too, and
  a game is added from a grid of its publisher's covers, on a step of its own. With `tradeSide` and `tradeGameCover`.
  Checked in the browser at 375 and 1280 with a real trade and a real refusal.
- **`activeTradesModal`** (2026-12-06), with `tradeSummary`, which League History uses too. What each side receives is
  covers (Steve), side by side on a phone again, as in Propose Trade: family 9 had stacked them when they were names. Not
  `unmount-lazy`, which takes the whole dialog out of the page, and the next click to open it was lost. Checked in the
  browser at 375 and 1280, on both, with a real trade rescinded, and with a failed one, a budget and a counter pick
  stubbed.
- **`createPublisherForm`**, **`changePublisherNameForm`**, **`changePublisherIconForm`**,
  **`changePublisherSloganForm`** and **`editAutoDraftForm`** (2026-12-06), together (Steve). Each is a form on
  `responsiveModal`, its button under its fields in place of the footer. `createPublisherForm` is in `leagueActionModals`
  now: inside the page's "You need to create your publisher" notice, it was removed halfway through closing. Each was
  really used in the browser at 375, with a failed create and a failed auto draft stubbed; at 1280 only the name, icon
  and auto draft forms were looked at.
- **`playerDraftGameForm`** (2026-12-06), in Make a Bid's two steps, with `leagueGameSearch`, which has an `after-results`
  slot for the unlisted game. That's a second step too. No line above the button, as in the drop forms: the bid forms have
  one above their fields (Steve asked). It scrolls to what went wrong, which is under the button and off a phone's screen.
  A pick refreshes the page itself, as well as through SignalR, so the store now ignores a league year that arrives after a
  newer one. Checked in the browser at 375 and 1280 with a whole draft's standard games, one of them unlisted, and a real
  refusal, and with an overridable warning, an ineligible slot, a failed request and an empty search stubbed.
- **`playerDraftCounterPickForm`** (2026-12-06), in the counter pick bid's two steps, the rest as `playerDraftGameForm`.
  Checked in the browser at 375 and 1280 with a draft's two counter picks, one of an unlisted game and the last of them
  ending the draft, and with a warning, a refusal, a failed request, a failed load and an empty list stubbed.
- **`specialAuctionsModal`** (2026-12-06), a manager's. The auctions and the search are one step, the chosen game and its
  end time the next. Not `leagueGameSearch`, whose lists are a publisher's: a manager may not have one. Cancelling asks
  first, as Pending Bids and Pending Drops do. Checked in the browser at 375 and 1280 with a real auction created and
  cancelled and two end times refused, and with an ended auction, an ineligible game, a game releasing today, a refused
  cancel, and failed and empty searches stubbed.
- **`eligibilityOverridesModal`** and **`tagOverridesModal`** (2026-12-06), together (Steve). Checked in the browser at 375
  with a league's real overrides, and at 375 and 1280 with several tags on a game, and at 1280 with none, stubbed. That's every modal on the list.

Tested 2026-12-06: all 192 UI tests pass. The screenshot compare against `2f7c2a0f9`, the last tested commit, changes only
the League page (the sidebar's renames and indents, Share beside Details, the publisher tables' frames), these modals,
Royale's icon form (Steve's new sentence) and Manager Draft's table (its Action heading), besides a few pixels at the
edges of other modals. axe is clean on every modal here. The compare opens a modal at its first step only, and has no page
with Create Publisher, Super Drop a Game or Select Counter Pick. Not tried on a real phone.

Notes:

- **The shared modal** (Steve, 2026-12-06): each modal moves to `generic/responsiveModal` as it's reached, and one that's
  a step deep once a game is chosen passes `on-back`, as Royale's Purchase Game does.
- **Small screens** ([Patterns](#to-settle-with-the-first-family-that-meets-them)): decide each `lg` and `xl` modal
  here as it's reached: full screen (`fullscreen="md"`, as Royale's Purchase Game), a drawer, a page or a box. The list
  by kind is in [known-issues/large-modals-on-small-screens.md](known-issues/large-modals-on-small-screens.md), with the
  results tables that are wider than a phone.
- **The rest of the game search** (step 7). Bid, Watchlist (`gameQueueForm`), Manager Draft and Player Draft
  repeat more than the search box: the Top Available and Watchlist buttons, the slot badges, the spinner, the
  results heading and table, "No games were found", and an identical `fetchGames`. They differ in which sources
  they offer, what choosing a game does (Watchlist adds it at once), and the unlisted game on the draft forms.
  It's `leagueGameSearch` (2026-12-06), which Make a Bid, Watchlist and Player Draft use, and
  Manager Draft in 10e.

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

Done, one at a time:

- **`invitePlayerForm`** (2026-12-06). Invite links are the main way in, and the direct invites stay (Steve), as one form
  that asks for an email address or a display name, whichever is chosen. Checked in the browser at 375 with links really
  created and deleted, real invites by email and by name and a real refusal, and with a failed load and the clipboard
  stubbed; at 1280 with two links, and in a year already started.
- **`manageActivePlayersForm`** (2026-12-06), the same table, on the shared modal. Conference's `manageActivePlayers` is a
  copy of the old one, for family 11. Checked in the browser with a player really made inactive at 1280 and active again at
  375, and a real refusal.
- **`createPublisherForUserForm`** (2026-12-06), as `createPublisherForm`. The sidebar only offers it while a player has no
  publisher, as it does Remove a Publisher. Checked in the browser at 1280, and at 375 with a publisher really created and a
  failed request stubbed.
- **`managerEditPublishersForm`** (2026-12-06). The drop counts are in two columns (Steve), and only the types the league
  limits, since the server refuses a change to an unlimited one or a count over a limit of 0. A count can go below 0: in
  the production snapshot, four publishers have one, which gives them more drops. Checked in the browser at 375 and 1280
  with a real edit and a real refusal, and with a third drop type stubbed.
- **`reassignPublisherModal`** (2026-12-06). One warning, what will happen, in place of four orange boxes; the rest is plain
  text. No typed confirmation any more (Steve): the same form undoes it. Checked in the
  browser at 1280 with no inactive players, and at 375 with a publisher really reassigned and reassigned back, and a failed
  request stubbed.
- **`disconnectPlayerModal`** (2026-12-06), laid out the same way (Steve): plain text, the choice, then one warning, in his
  words. "Disconnect Player" has to be typed (Steve): it's rare, and what it deletes doesn't come back. The sidebar
  hides it when there's no one to disconnect. Checked in the browser at 1280, and at 375 with a player really disconnected,
  then given the publisher back, and a failed request stubbed.
- **`removePublisherModal`** (2026-12-06), laid out the same way. Its typed confirmation is only asked for once the draft
  has started (Steve), as its warning is. It's only in the sidebar once a player has been disconnected.
  Checked in the browser at 1280 with a publisher really removed before a draft, and at 375 after one with a failed
  request stubbed. No UI test covers it.
- **`removePlayerModal`** (2026-12-06), laid out the same way, with no warning or confirmation: inviting the player again
  undoes it. It lists players with a publisher too, whom the server refuses to remove (Steve): a manager looking for one
  finds them, and the refusal says what to use instead. The sidebar hides it while the manager is the only player. Checked
  in the browser at 375 with a player really removed and a real refusal, and at 1280. No UI test covers it.
- **`transferManagerModal`** (2026-12-06), laid out the same way, its warning in Steve's words as it was. It isn't only there
  for the manager any more, or using it would cut it off as it closes, as Create Publisher was. Checked in the browser with
  a league really transferred at 375 and back at 1280, and a failed request stubbed. That's every player and publisher
  modal.
- **`managerClaimGameForm`** (2026-12-06), in Player Draft's two steps, with an unlisted game as one way to the second. Not
  `leagueGameSearch`, for Special Auctions' reason. The server's two questions (override the warnings, or use an ineligible
  slot) are `useManagerClaim` and `managerClaimSubmit`, which the other forms that give a publisher a game get too. Checked in
  the browser at 1280 with a real refusal, and at 375 with a released game really added over its warnings and an unlisted one
  added, and with an ineligible slot and a failed request stubbed.
- **`managerAssociateGameForm`** (2026-12-06), in the same two steps: the game to link and the search, then the master game. The
  publisher and game dropdowns are `publisherGameSelects`, which the next three use too. Checked in the browser at 375 with a
  game really linked.
- **`removeGameForm`** (2026-12-06), a form on the shared modal, and a small box on a large window. Checked in the browser at 1280
  with a game really removed and a failed request stubbed.
- **`manuallyScoreGameForm`** (2026-12-06), the same. Any number is still allowed: in the production snapshot the scores managers
  gave run from -99 to 999. Checked in the browser at 375 with a score really given and removed.
- **`manuallySetWillNotReleaseForm`** (2026-12-06), the same. Checked in the browser at 1280 with a game really set and cleared.
- **`manageEligibilityOverridesModal`** (2026-12-06), as Special Auctions: the overrides and the search are one step, the chosen
  game the next, and it goes back to the overrides once one is set. Its special slots warning is above the buttons. The search
  is `masterGameNameSearch`, pulled out of Add Publisher Game, Associate Publisher Game and Special Auctions first. Checked in
  the browser at 375 with a game really banned and reset and special slots stubbed, and at 1280 with a failed request stubbed.
- **`manageTagOverridesModal`** (2026-12-06), the same. The tags start empty, as they did: **for Steve**, they could start with the
  game's own, since an override replaces them all. Checked in the browser at 375 with a game's tags really overridden and
  reset. That's every game modal.
- **`managerSetAutoDraftForm`** (2026-12-06), as Edit Auto Draft: the form, then what its choices mean. On a phone each
  publisher's name, mode and checkbox are stacked. Checked in the browser at 375 and 1280 with a real change and a failed
  request stubbed.
- **`managerDraftGameForm`** (2026-12-06), as Player Draft, with `leagueGameSearch`, which takes the publisher to search for. It
  drafts for whoever was next when it opened: if they pick for themself meanwhile, the server refuses the manager's pick.
  Checked in the browser at 375 and 1280 with a real pick, and an unlisted one really refused that way.
- **`managerDraftCounterPickForm`** (2026-12-06), the same, as Player Draft's counter picks. Checked in the browser at 375 with a
  draft's two counter picks, one of an unlisted game and the last ending the draft, and with an overridable warning stubbed.
- **`draftCompleteModal`** (2026-12-06), still a small box. Its message about the next draft is only for when there is one.
  Seen in the browser as a draft ended, for a league with one draft.
- **`editDraftOrderForm`** (2026-12-06). The same choices, and Manually is a second step, where the order is dragged as Pending
  Bids' is. Checked in the browser at 1280 with the order really dragged and saved, really set at random and a failed request
  stubbed, and dragged at 375 with the mouse and with simulated touches. Not tried with a finger.
- **`draftScheduleModal`** (2026-12-06), as Eligibility Overrides, its table cards on a phone. Checked in the browser at 375 and 1280
  with two drafts.
- **`changeLeagueOptionsForm`** (2026-12-06), a form on the shared modal, its text as it was. Checked in the browser with a league
  really made public at 375 and private again at 1280, and a failed request stubbed.
- **`addNewLeagueYearForm`** (2026-12-06), the same. Checked in the browser at 375 with the years and the new one stubbed: no seeded
  league is missing a year that's open. It goes on to Edit League, and Back from there is the league.
- **`managerMessageModal`** (2026-12-06), the same. Checked in the browser at 375 with a message really posted.
- **`underReviewModal`** (2026-12-06), the same, with its time limit as the one warning, above the button. Checked in the browser at
  375 and 1280 with a finished year stubbed and a real refusal: the seeded database has no finished year with a league in it.
  That's every league modal.
- **`setPauseModal`, `undoLastDraftActionModal`, `skipCurrentDraftPickModal`, `resetDraftModal`, `startDraftModal`** (2026-12-06), the
  draft's confirmations (Steve): each names its action in its title and on its button, and stays open until it's done. Skip is
  just the button, since Undo Last Drafted Game takes a skip back, except for one that ends the draft, after which the server
  refuses both Undo and Reset. Reset keeps "RESET DRAFT", as it loses every pick. Checked in the browser with a draft really
  paused, skipped and undone at 1280, and reset, started, resumed and ended by a skip at 375, with a real refusal. That's every
  modal in 10e.

`ManagerRosterTests`, `DraftControlTests`, `DraftingTests` and `ManagerPlayerTests` are updated for it. Tested 2026-12-07, in the
[final review](vue3-final-review.md).

### 11. Conference

Pages: `conference`, `conference-history`. Components: `conference/` (`conferenceManagerActions`,
`conferenceYearStandings`) and its ten modals. Captured as `conference-manager`.

- **For Steve:** the pages load through the conference store, outside `useRequest`.
- UI tests today: `ConferenceTests`.

Done so far:

- **`conference`** (2026-12-06), with `conferenceYearStandings` and the Manager Actions button. It has the League page's
  header and notices; the styles they share are in `_site.scss` (`title-with-button`, `manager-line`,
  `manager-message-title`). The actions stay a dropdown: ten of them, all the manager's, don't need a sidebar
  (Steve agreed).
- **`conference-history`** (2026-12-06), as League History is.
- **The nine modals but Assign Players** (2026-12-06), as their League counterparts are: `invitePlayers`,
  `addLeagueToConference`, `conferenceManagerMessageModal`, `addNewConferenceYear`, `renewLeagueForNewYear`,
  `manageActivePlayers`, `editConferenceSettings`, `promoteNewConferenceManager`, `reassignLeagueManager`. Invite/Remove
  Players lists players who are in a league, though the server refuses to remove them: the refusal says what to do first.
  Checked in the browser on a new conference with all but the two year modals really used, at 375 or 1280, and real
  refusals from Invite/Remove Players, Edit Conference Settings and Promote; the year modals with their data and answers stubbed, since the
  seeded database has one open year.
- **`assignPlayers`** (2026-12-06), with `assignedPlayerList`. Dragging stays on a large window, and on a phone each player has
  a dropdown of the leagues (Steve). On a touch screen wide enough to drag, a row is picked up by holding it, so the modal can
  still be scrolled. Locking still saves at once, with any moves first, and otherwise moves wait for the button. Checked in the browser at 1280 with a real
  mouse drag, locked leagues refusing players both ways and a real save, and at 375 with a real save. Not tried with a finger.

That's every file in the family. Tested 2026-12-07, in the [final review](vue3-final-review.md).

- **Locked leagues** (2026-12-06, Steve): the server refuses to change one, which it was meant to and never did
  (`ConferenceLockTests`).
- **Someone in two of the conference's leagues** isn't supported by Assign Players, and stays that way (Steve, 2026-12-06): the
  conference sorts it out by hand. Moving them moves their publisher from the other league too, even from a locked one, or with a
  publisher in each, fails with "Something went wrong when re-assigning users."

### 12. Admin pages

Pages: `admin-console` (with `admin/recentJobsTable` and `admin/serviceMonitor`), `admin-support-tickets`,
`admin-site-announcements`, `active-master-game-requests`, `active-master-game-change-requests`,
`pending-master-game-updates`, `master-game-creator`, `master-game-editor`, `action-processing-dry-run-results`.

Done on its own branch, `admin-pages`, beside family 11, and merged once both had every file done (Steve, 2026-12-06).

Done, one at a time:

- **`admin-console`** (2026-12-06), with its Grant Super Drops modal, which closes as the job is queued, as the other jobs'
  confirmations do: the page's banner says what became of it. Checked in the browser at 375 and 1400 with every action
  stubbed: merges, both switches and their refreshes, refused and failing, the snapshots and a queued job.
- **`recentJobsTable`** (2026-12-06). It was cards on a phone for a commit, until Steve saw it: jobs are scanned down their
  columns, which cards lose, and he's the only one who uses the page. So it scrolls sideways, below about 1400px. Checked
  in the browser at 375 and 1400 with a queued, a stuck, a failed and a cancelled job, and failed loads, stubbed.
- **`serviceMonitor`** (2026-12-06). Each service is a card on a phone, the first `b-table` that's a `.card-table`: its fields'
  `tdAttr` gives the `data-label`s. Its details are a description list, but not a `.label-value-list`:
  in a column that narrow, the labels wrapped beside their values. Checked in the browser at 375 and 1400 with every
  service's log links, a draining worker and a failed refresh stubbed. That's all of the Admin Console.
- **`admin-support-tickets`**, **`admin-site-announcements`**, **`pending-master-game-updates`** and
  **`action-processing-dry-run-results`** (2026-12-06), together (Steve): bugs, names and headings, with their layouts as they
  were. Checked in the browser at 1200, Support Tickets at 375 too: the dry run with the seeded database's bids and drops, the
  pending updates only loaded, and the other two with searches, tickets and announcements stubbed, refused and failing.
- **`active-master-game-requests`**, **`active-master-game-change-requests`**, **`master-game-creator`** and
  **`master-game-editor`** (2026-12-06), together. Someone else works through these requests too, so how they work stays the
  same (Steve), including where Assign Game and Respond open their forms: above and below the list, with no jump to them.
  Checked in the browser at 1200 with the seeded requests, and every action stubbed, refused and worked. That's every page.

Tested 2026-12-07, in the [final review](vue3-final-review.md). `RouteSmokeTests` asserts a clean axe scan on every page.

Left for later:

- The banner is at the top of the page, so on a phone, or scrolled down to Other Jobs, a failure can go unseen.
- Closing a modal opened from a menu leaves the focus on the page, not on the menu's button.

Notes:

- **Master Game Creator and Editor** nest `lg-10` blocks inside the page column (step 6). Fixed.
- **Master Game Creator's "(Settings)"** is a `span` with `v-b-modal` and `fake-link` (item 13). Fixed.
- **Unlabelled** (item 11): the Admin Console's confirmation box (Grant Super Drops, axe `label`), and an
  autocomplete on Master Game Editor (axe `label`), which is `masterGameTagSelector`'s `multiselect`; Master
  Game Creator's is the same, under the same `<h3>Tags</h3>`. The Recent Jobs filters' two `multiselect`s have
  only their placeholders, which go once a choice is made. `multiselect` and `masterGameTagSelector` take an
  `id` for a `<label for>` to point at. Fixed.
- **The Admin Console's table** breaks `scrollable-region-focusable` at 375px. Fixed: Services' rows are cards there.
- **`b-dropdown-item-button`** (bootstrap-vue-next 1.2.3) gives each item `role="menu"`, so a screen reader
  announces a menu with no name: the Admin Console's Other Jobs and the year menus. An attribute passed to it wins,
  so `role="menuitem"` on each item fixes it. Done on the Admin Console and in the game search's My Other Watchlists,
  the only two that use it.
- The admin pages' one banner for "the last thing you did" follows step 7's convention for it. On Support Tickets and Site
  Announcements, it's cleared as the next thing starts, and an error that isn't that thing's no longer hides it.
- **Uncaught load** (item 1): `interLeagueStore.refreshBasicData`, which the Admin Console calls. Fixed.

### 13. Page headers

After the other families, across every page: the line under each page's heading becomes one global CSS rule, and
the `<hr>`s that draw it today go (Steve, 2026-12-05). An `<hr>` there isn't a break between topics, since none has
started; a screen reader announces "separator" after every page's heading. One rule for every page also makes each
page have exactly one real heading for it to sit under.

Every page is done (2026-12-06), starting with Contact and How to Play. The rule: a page opens with `<header class="page-header">`, its `h1`
and what belongs with it, and the class draws the `<hr>`'s line under the whole block, from the same `$hr-*` variables
as `.topic-break`, beside it in `_bootstrap-overrides.scss`. A page whose header is a design of its own goes without the
class, so nothing has to opt out.

The shapes, each with the page that settled it:

| Shape | Settled on | Then | Pages |
|---|---|---|---|
| `h1`, then `<hr>` | Contact (done) | Looks the same, without the `<hr>` | All done: About, Community, Create Conference, Create League, Discord Bot, FAQ, Master Game Change Request, Master Game Request, Site Updates, Top Bids and Drops |
| `h1` with no line | How to Play (done) | Gains the line; text that introduces the page goes below it | All done: Action Processing Dry Run Results, Admin Console, Advanced Game Stats, Game Changes, Most Desired Reviews, Not Found |
| `h1` beside a year select | Public Leagues (done) | The line under both. `.page-header` lays them out: the title and its controls at either end of a row, centred on each other, the controls under the title where they don't fit. Anything else under the title is a full-width row of the header, after the controls, so they stay centred on the title. A second name (League's) is part of the title's block instead, or on a phone the controls would come between the two. Each page's own copy of that layout goes | All done: Conference, League, Master Games |
| `h1`, then buttons or links | Master Game Creator (done) | Links under the title, in a block with it, above the line. The buttons went right of the title at first, then either became links or left the header (Steve) | All done: Active Master Game Requests, Active Master Game Change Requests, Site Announcements, Support Tickets, Master Game Editor, Pending Discord Game Updates, League All Time Stats, League History, Conference History, Edit League, Manage Drafts, Master Game (in its column beside the cover art) |
| A header of its own | Fantasy Critic Plus | No `page-header`, no line; nothing to change | Critics Royale, Home, Publisher, Royale Group, Royale Group Quarter, Royale History, Royale Publisher, Welcome |

The account pages are Razor with their own stylesheet (`identity.css`), so the rule doesn't reach them.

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
| 10c | League page: the actions | A column beside the page from lg (`col-xl-3 col-lg-4`) and stacked above everything below it, so on a phone a manager scrolled past their publisher and about 40 links to reach the standings; one long list under headings | A sidebar down the window's left edge in the nav's colour, kept in view below the nav, that collapses to an icon rail (remembered); below lg a sheet from the bottom, opened from a bar of four actions and Expand. Every action is an icon button in a section or group, in one place at a time ([10c](#10c-visual-changes)) |
| 10c | League page: the publishers | One per row from 992 to 1199px beside the actions, leaving an empty column in a large league | Two to a row wherever their space is 700px, whatever the sidebar is doing |
| 10c | League page: the header | All-Time League Stats, View Royale Group and Enable Royale in a row of links under the league's name | In the sidebar's first section |
| 10c | Every page from lg up | The top nav scrolled away with the page | It stays at the window's top; jump links, `scrollIntoView`, the router's hash scrolling and toasts stop below it |
| 10c | League page: the manager's actions | Start New Year was offered with no year to start; a manager of a live year had the read-only Eligibility and Tag Overrides beside the editable ones | Start New Year only when a year is open to start; the editable ones only while the year is live, the read-only ones after |
| 10c | League page: draft status | Told the manager to look under 'Draft Management', a heading the sidebar no longer has | The sentence drops the heading (Steve) |
| 10c | Royale's Purchase Game | On a phone, a box over a page that scrolls, so its header scrolled away with the results | Full screen below md: the header stays and the body scrolls (Steve, [large modals](known-issues/large-modals-on-small-screens.md)) |
| 10d | Make a Bid | A box over the page on a phone; choosing a game added it under the search, which stayed, and the only way back to the list was to search again | The shared modal: full screen on a phone, and the chosen game replaces the list, with Go Back (or the phone's arrow and Back) to the same page, scroll and Select button, where a placed bid returns too |
| 10d | Make a Bid | Place Bid sent an empty, negative or over-budget amount, or one below the league's minimum; Enter did nothing; the amount started at 0 even when the minimum was higher (items 8 and 10) | A form that Enter submits; the amount starts at the minimum bid, and outside the minimum and the budget it shows why and disables Place Bid |
| 10d | Make a Bid | "Allow bid to succeed..." stayed checked for the next game, and after closing the modal (item 9) | Every choice starts afresh with each game |
| 10d | Make a Bid, with special auctions | Each auction's form had the same field ids, so a label could focus another auction's hidden field (item 14) | Ids of its own for each form |
| 10d | Make a Bid | A failed request's message was at the top, out of view of Place Bid; the result box was unannounced, headed by an h3 | Both are alerts under Place Bid; the box's title is a 20px line, as the League page's status boxes |
| 10d | Bid, Watchlist and draft modals: the slot badges | Spans that searched on a click: no keyboard, and read as "REG" and "FLX" (item 13) | Buttons that say which is selected, named "Regular Slot" and "Flex Slot" with its tags. Looks the same |
| 10d | Every league modal with a game list | The Select buttons' column had no heading, and every button was named "Select" | Headed Action; each button is named with its game, as Purchase Game's |
| 10d | League page: the phone bar's popovers | A tap opened one that stayed over the modal it opened, and closing the modal opened it again, since focus went back to the button (Steve) | Only for a mouse over the item, closing when it's pressed. Not on the click: `v-b-modal` adds its listener again on every render, so a render during the click loses it |
| 10d | Every full screen modal | It slid in over a page that stayed where it was (Steve) | The page slides off to the left with it, and back when it closes ([large modals](known-issues/large-modals-on-small-screens.md)) |
| 10d | Make a Counter Pick Bid | The game was chosen from an unlabelled dropdown of names (axe `select-name`), with no release date, hype or owner (item 11) | The draft's counter picks table, then the chosen game's summary and its owner with the bid's form, in the same two steps and shared modal as Make a Bid |
| 10d | Make a Counter Pick Bid | Place Counter Pick Bid sent an empty, negative or over-budget amount, or one below the league's minimum; Enter did nothing (items 8 and 10) | As Make a Bid: a form that Enter submits, an amount that starts at the minimum bid, and a message when it's outside the limits |
| 10d | Make a Counter Pick Bid | While the games loaded, or with none to pick, the dropdown was just empty (item 7) | A spinner, then "No games are available for counter picks.", as the draft's form says |
| 10d | Counter picks tables | An unlinked game's release date wasn't bold like the others | Bold |
| 10d | Full screen modals with a step: Purchase Game and the two bid forms | While one slid between its list and the chosen game, its header vanished if the page behind was scrolled (Steve): the animation left everything but the body out of its picture, which Chrome then drew wrongly | The header stays put: the rest of the page is in the picture, and doesn't animate |
| 10d | Pending Bids | Edit opened the bid's form under the table, with no way out but closing the modal; a bid's amount could be saved empty, over budget or below the minimum, and Enter did nothing (items 8 and 10) | Editing is a step of its own, with Go Back; a form that Enter submits, with the bid forms' limits |
| 10d | Pending Bids | On a phone, a table of eight columns that scrolled sideways (axe `scrollable-region-focusable`), in a box over the page | Full screen, each bid a card; only its name, amount and priority while they're put in order |
| 10d | Pending Bids | Change Priorities floated beside the table, stayed on the next time the modal opened, and showed the old priorities while dragging; it was there with one bid or none (item 9) | In a row above the table; off when the modal opens; the priorities follow the order; only with two bids or more |
| 10d | Pending Bids | Edit and Cancel each had a column headed with their own name, and every button the same name; "Fail if no eligible slot?" showed in leagues without special slots, where it can't be set; game names were plain text | One Action column, each button named with its game; that column only with special slots; game names open their popover |
| 10d | Pending Bids | With no bids, an empty table (item 7) | A notice, for Steve to write |
| 10d | Pending Bids: the cancel confirmation | The dialog had no name | Named by its question |
| 10d | Make a Bid, Make a Counter Pick Bid | With a budget below the league's minimum bid, the button was disabled with no reason | The amount's message shows as the form opens |
| 10d | Every game name on a phone | Its popover opened beside it, so a long name's was mostly off the screen (Steve) | Below the name, or above it where there's more room, 8px from the screen's edges |
| 10d | Game names in a modal | The modal kept the focus, so the popover's links couldn't be reached by keyboard, and Escape closed the modal and left the popover over the page | The popover is part of the modal: focus goes into it, Escape closes it first, and it goes when the modal does |
| 10d | Every page on a phone: toasts | At the top, over a full screen modal's header, its way back and its first notice (Steve) | At the bottom, above the League page's bar while that's in view, and moving with it as it comes and goes |
| 10d | Every page: toasts | The border and shadow were too faint to see, so a toast blended into the page, and most of all into an info alert (Steve). The close button was right after the message | A half white border and a darker shadow. The close button is at the toast's right |
| 10d | Drop a Game | The dropdown offered games with a drop request already, which the server refuses; a refusal stayed up under the next game chosen; the button only appeared once a game was chosen (items 8 and 9) | Those games aren't offered; choosing a game clears the last one's message; the button comes with the chosen game, on a step of its own |
| 10d | Drop a Game | Only the game's name, with nothing to check before dropping it; with no games, an empty dropdown (item 7) | A table with each game's release date and hype factor, then the chosen game's summary; "No games were found." |
| 10d | Drop a Game | On a phone, a box over the page; the drops remaining were a bulleted list of labels and values | The shared modal, full screen on a phone; a description list |
| 10d | Super Drop a Game | A counter pick looked like any other game | "(Counter Pick)" after its name, as in Propose a Trade |
| 10d | Super Drop a Game | As Drop a Game: a refusal stayed up under the next game chosen, the button only appeared once a game was chosen, and there was nothing to check before dropping it (items 7, 8 and 9) | As Drop a Game; with no super drops left, no games are listed |
| 10d | Super Drop a Game | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10d | Super Drop a Game | One click dropped the game at once, for good (Steve) | A confirmation box first, as cancelling a bid has; Back on a phone closes it |
| 10d | League sidebar | Drop a Game and Pending Drops showed in a league whose settings allow no drops, where the server refuses every request | Hidden there, by the server's own rule; Use a Super Drop still shows for a player who has one |
| 10d | Pending Drops | A footer whose Cancel and OK both only closed it, under the Cancel that cancels a drop | No footer |
| 10d | Pending Drops | With no requests, a table of headings alone (item 7); a game's name was plain text; the confirmation had no name | "You do not have any pending drops."; the name opens the game's popover, as in Pending Bids; named by its question |
| 10d | Pending Drops | On a phone, a box over the page | The shared modal, full screen on a phone; Back closes the confirmation first |
| 10d | Watchlist | The watchlist was under a search and a page of results, each with a heading, and a rule between (Steve) | The watchlist first; adding games is a step of its own, behind a button |
| 10d | Watchlist | Adding, removing or noting a game threw away an order not yet saved; ranks didn't follow a drag until it was | Change Rankings turns ordering on, and the rest waits; ranks follow the drag |
| 10d | Watchlist: notes | The box closed before they were saved, so a failure lost them; the field had no label (item 11) | It stays open, with the error, until they are; labelled |
| 10d | Watchlist: adding a game | Games already on it looked like any other, and adding one again was refused; the toasts didn't say which game | Marked in the results; the toasts name the game |
| 10d | Watchlist: My Other Watchlists | An empty menu for someone with no other leagues | Not there |
| 10d | Watchlist | With no games, a table of headings alone (item 7) | A message, for Steve to write |
| 10d | Watchlist | On a phone, a box over the page | The shared modal, full screen on a phone; Back leaves the notes, then the search, then the modal |
| 10d | Propose Trade | Games were chosen in narrow dropdowns that cut off their names, to a few letters on a phone, and Add Game and the budgets didn't line up (Steve) | Covers with names under them, which open the game's popover; chosen from a grid of covers; the two sides line up |
| 10d | Propose Trade | Choosing another publisher kept the games to receive, which the server then refused (item 6) | They're cleared, with that side's budget |
| 10d | Propose Trade | A game could be added twice, a row left empty, and an unlinked game offered, all refused | Each game once, no empty rows, and only linked games |
| 10d | Propose Trade | A budget more than the publisher has, or below 0, was only refused once sent; a message of spaces too (item 8) | Said under the field, with the button disabled; a message of spaces is none |
| 10d | Propose Trade | The game selects and budgets had no labels (item 11); the remove buttons were dark grey on grey; a warning stayed up once it was put right | Labelled; white on black; it goes, or gives way to the next |
| 10d | Propose Trade | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10d | Active Trades, League History: trades | What each side receives was a list of names in grey boxes | Covers with names under them, which open the game's popover; they aren't fetched until the trade is open |
| 10d | Active Trades | A failed action's error and an unsent comment were still there when it was opened again (item 2); "There are no active trades" was announced as an alert (item 3) | It starts afresh each time; a plain notice |
| 10d | Active Trades | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10d | Create Publisher, Change Publisher Name, Icon and Slogan, Edit Auto Draft | Enter did nothing: the button had no form | Enter submits |
| 10d | Create Publisher, Change Publisher Name, Slogan | A name over 100 characters or a slogan over 255 was only refused by the database | The field stops there |
| 10d | Change Publisher Name | The same name could be saved, and the league's Discord channel told of it | The button is disabled until the name is different |
| 10d | Change Publisher Icon | A space after the emoji made it two characters, and a space alone was an icon; the instructions went once there was an icon, which moved the field | Trimmed; the instructions stay, and the field is marked when it's wrong |
| 10d | Edit Auto Draft | The select had no label (item 11); the toast named the mode by its code ("StandardGamesOnly", "All") | Labelled; the toast has the option's own words |
| 10d | Edit Auto Draft | On a phone, the button was below the explanation, off the screen | The explanation is under the button |
| 10d | Create Publisher, Change Publisher Name, Icon and Slogan, Edit Auto Draft | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10d | Select Draft Game | The chosen game came up under the search, and couldn't be changed without searching again; on a phone, a box over the page | A step of its own, with a way back to the list; the shared modal, full screen on a phone |
| 10d | Select Draft Game | The custom game name had no label (item 11) and took a name of spaces, or one too long to save | Labelled; blank disables the button, and it stops at 150 |
| 10d | Select Draft Game | The ineligible slot question was under the button, which could be pressed again without answering it | Above the button, which is disabled until it's answered |
| 10d | Select Draft Game | The manager was told to use "Select Next Game" under "Manager Actions", which are gone | "Draft Game for Next Player" in the sidebar |
| 10d | Select Draft Game | A second click as the modal closed could try to draft the game again | The button stays disabled |
| 10d | League | An older refresh that finished last replaced a newer one, in a draft especially | The newest is kept |
| 10d | League page: live draft updates | After a lost connection came back, the page didn't show what was drafted in the meantime, or whose turn it was, until the next pick; after 42 seconds without one it stopped trying, and never updated again | It refreshes once it's back, and keeps trying every 10 seconds for as long as the page is open |
| 10d | Select Counter Pick | The chosen game came up under the list, off a phone's screen; on a phone, a box over the page | A step of its own; the shared modal, full screen on a phone |
| 10d | Select Counter Pick | Who owns the game was shown only for an unlisted one, and on a phone the list doesn't say | Shown for every game |
| 10d | Select Counter Pick | A refusal a league manager can override was an error like any other | A warning that says so, as in Select Draft Game |
| 10d | Every checkbox | Unchecking one set its value to undefined, so a request left it out. In Manage Drafts, "Require counter picks to be made on games taken during this draft" was then saved as checked, the server's default (Steve) | `BApp`'s defaults give `BFormCheckbox` an unchecked value of false, and the server has no default |
| 10d | Manage Special Auctions | The chosen game came up under the list of auctions and the search; on a phone, a box over the page, its table scrolling sideways | A step of its own; the shared modal, full screen on a phone, with the auctions as cards |
| 10d | Manage Special Auctions | Cancel ended the auction for everyone at one click, from the End Time column | It asks first, and has a column of its own |
| 10d | Manage Special Auctions | A search that found nothing said nothing | "No games were found." |
| 10d | Manage Special Auctions | The end time's label wasn't tied to it (item 11), and "Active Special Auctions" was a `<label>` (item 12); Enter didn't create the auction; several reasons for a refusal ran together on one line | Labelled; a heading; a form; a line each |
| 10d | Eligibility Overrides, Tag Overrides | With no overrides, only a table's headings; game names were plain text; on a phone, a box over the page | A notice; they open the game's popover, as elsewhere; the shared modal, full screen on a phone |
| 10d | Tag Overrides | A game's tags touched each other | A gap between them |
| 10e | Invite a Player | The email address, "OR", and the display name and number were all shown at once, and with both filled in the email was ignored | A choice of Email Address or Display Name, and only its fields |
| 10e | Invite a Player | Create Invite Link was there with two links, where the server refuses a third | Hidden until one is deleted |
| 10e | Invite a Player | The link boxes and the Copy and Delete buttons didn't say which link (item 11); the instruction was a `<label>` (item 12); Enter did nothing; errors were at the top, away from what failed | Each is numbered, as Royale's; a paragraph; Enter sends the invite; each error is under its own part |
| 10e | Invite a Player | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Manage Active Players | Only the small checkbox could be clicked; Enter did nothing; Set Active Players could be pressed with nothing changed | The player's name checks it too, in taller rows with the site's checkboxes; Enter submits; disabled until something changes |
| 10e | Manage Active Players | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | League sidebar | Create Publisher For User showed when every player had a publisher, and opened an empty dropdown | Hidden then |
| 10e | Create Publisher For User | Enter did nothing; a name over 100 characters was only refused by the database | Enter submits; the field stops there |
| 10e | Create Publisher For User | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Edit Publishers | The four drop counts were a long column, in another order than elsewhere, and there for types the league doesn't allow or doesn't limit, where every change was refused | Two columns, in the usual order, with only the types that can be changed |
| 10e | Edit Publishers | An empty or out of range number, or no change at all, was only refused once sent; Enter did nothing; a refusal stayed up under the next publisher chosen (items 8 and 9) | Said under the field, with the button disabled; Enter submits; choosing a publisher clears it |
| 10e | Edit Publishers | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Reassign a Publisher | Four orange warnings, only one of them about what will happen; with no inactive players, a dropdown that led nowhere (item 7) | Plain text, and one warning under the choices; only the notice |
| 10e | Reassign a Publisher | It stayed open once the publisher was reassigned; it asked for "Reassign Publisher" to be typed, though the same form undoes it (Steve); Enter did nothing | It closes; just the button; Enter submits |
| 10e | Reassign a Publisher | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Disconnect a Player | One click deleted the player's bids, drops and watchlist, and rejected their trades, for good | "Disconnect Player" has to be typed first |
| 10e | Disconnect a Player | All of its text was in one orange warning; Enter did nothing | Plain text, with one warning above the button; Enter submits |
| 10e | Disconnect a Player | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | League sidebar | Disconnect a Player showed when only the manager had a publisher, or no one did, and opened an empty dropdown | Hidden then |
| 10e | Remove a Publisher | The typed confirmation had no label (item 11), and stayed when another publisher was chosen (item 9); its instruction was a second orange warning; Enter did nothing | Labelled by its instruction; cleared; one warning, above it; only asked for once the draft has started (Steve); Enter submits |
| 10e | Remove a Publisher | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | League sidebar | Remove a Player From the League showed while the manager was the only player, and opened an empty dropdown | Hidden then |
| 10e | Remove a Player From the League | Its text was all in a blue box; Enter did nothing; a refusal stayed up under the next player chosen (item 9) | Plain text; Enter submits; choosing a player clears it |
| 10e | Remove a Player From the League | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | League sidebar | Promote new League Manager showed while the manager was the only player, and opened an empty dropdown | Hidden then |
| 10e | Transfer Manager | Once used, it vanished partway through closing, with the manager's other modals; Enter did nothing | It closes; Enter submits |
| 10e | Transfer Manager | A wide box for one dropdown, the warning above it; on a phone, a box over the page | A small one, the warning above the button; the shared modal, full screen on a phone |
| 10e | Add Publisher Game | The search, its results, the game, the publisher and the result were one long column, with two kinds of error at the top, off the screen | Two steps, the list then the game, as Player Draft; what went wrong is under the button |
| 10e | Add Publisher Game | An override ticked for one publisher stayed ticked when another was chosen, or Counter Pick was changed; the button could be pressed again without answering | Changing either asks again; the button waits for a yes |
| 10e | Add Publisher Game | The checkboxes sat below and left of their labels; a custom name over 150 characters was only refused by the database | The site's checkboxes; the field stops there |
| 10e | Add Publisher Game | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Associate Publisher Game | The search was there before there was a game to link, and Associate game did nothing until one was chosen; the master game was only a name | The search comes with the game, whose name it starts with; the master game is a second step, with its cover and details |
| 10e | Associate Publisher Game | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Remove Publisher Game | Choosing another publisher kept the first one's game, which Remove Game then asked to remove from the second; Enter did nothing | Choosing a publisher clears the game; Enter submits |
| 10e | Remove Publisher Game | A wide box for two dropdowns; on a phone, a box over the page | A small one; the shared modal, full screen on a phone |
| 10e | Manually Score Publisher Game | Choosing another publisher kept the first one's game and score; its checkbox sat below and left of its label; Enter did nothing | Choosing a publisher clears them; the site's checkbox; Enter submits |
| 10e | Manually Score Publisher Game | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Manually Set Will Not Release | Choosing another publisher kept the first one's game; its text was in a blue box; Enter did nothing | Choosing a publisher clears the game; plain text; Enter submits |
| 10e | Manually Set Will Not Release | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Manage Eligibility Overrides | The chosen game was only a name, under the search; its warning came before there was a game; errors were at the top | A second step, with its cover and details, and the warning above its buttons; each error is beside what failed |
| 10e | Manage Eligibility Overrides | The overridden games had no details, and every Reset button had the same name (item 11) | Each has its popover, as in Eligibility Overrides; Reset says which game |
| 10e | Manage Eligibility Overrides | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Manage Tag Overrides | The chosen game was only a name, so its own tags weren't in sight; the tag box had no label (item 11); Set Tags could be pressed with none | A second step, with its cover, details and tags; labelled Tags; disabled until there's a tag |
| 10e | Manage Tag Overrides | The overridden games had no details, and every Reset button had the same name (item 11) | Each has its popover, as in Tag Overrides; Reset says which game |
| 10e | Manage Tag Overrides | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Edit Player Auto Draft | The modes had no labels (axe `select-name`), and each checkbox was "Only from Watchlist" (item 11); Enter did nothing | Labelled by the publisher's name; each checkbox says whose it is; Enter submits |
| 10e | Edit Player Auto Draft | On a phone, the name, mode and checkbox squeezed onto one line, in a box over the page | Stacked, in the shared modal, full screen on a phone |
| 10e | Manager's Select Draft Game | If the player picked for themself while it was open, the manager's pick went to whoever was next then | It's for the publisher it opened for, or it's refused |
| 10e | Manager's Select Draft Game | The search, its results, the game and the result were one long column; its text was in a blue box, and two lines of it were labels (item 12); the custom name had no label (item 11) | Player Draft's two steps; plain text; labelled |
| 10e | Manager's Select Draft Game | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Manager's Select Counter Pick | A dropdown of names; if the player picked for themself while it was open, the manager's pick went to whoever was next then | The table and second step of the player's Select Counter Pick; refused then |
| 10e | Manager's Select Counter Pick | The question about overriding came after the button, under an "Error!" | Above the button, under a "Warning!" |
| 10e | Manager's Select Counter Pick | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Draft Complete! | After the last of several drafts, it talked about the next draft | What a league with one draft gets |
| 10e | Set Draft Order | Manually opened the list under the other choices, which stayed; its button was yellow, as a warning; the error was at the top | A second step; grey, as the other options; under the buttons |
| 10e | Set Draft Order | Its text was all labels (item 12) | Paragraphs |
| 10e | Set Draft Order | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Draft Schedule | An OK button that only closed it; on a phone, a table wider than the box over the page | No footer, as the overrides; cards, in the shared modal, full screen on a phone |
| 10e | Change League Options | Change Settings could be pressed with nothing changed; a name over 150 characters was only refused by the database; Enter did nothing; the error was at the top, off the screen | Disabled until something changes; the field stops there; Enter submits; under the button, and scrolled to |
| 10e | Change League Options | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Start New Year | Its text was in a blue box; Enter did nothing; a refusal stayed up under the next year chosen (item 9) | Plain text; Enter submits; choosing a year clears it |
| 10e | Start New Year | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Post New Message to League | Once ticked, "Show message to users not in league?" stayed ticked for the next message | Cleared each time it opens |
| 10e | Post New Message to League | On a phone, a box over the page | The shared modal, full screen on a phone |
| 10e | Mark Under Review | Once used, it changed to the other choice, title and all, as it closed | It stays as it was until it's gone |
| 10e | Mark Under Review | All of its text was in an orange or blue box; the button was yellow or grey, in a footer; on a phone, a box over the page | Plain text, with the time limit as a warning above the button; the site's orange; the shared modal, full screen on a phone |
| 10e | Pause, Undo, Skip and Reset Draft | Each was titled "Warning!" with an OK button, and closed before it was done, so a refusal was a red toast | The action's name on both; it stays open until it's done, with a refusal under the button |
| 10e | Start Draft | The same, with a refusal at the top of the page | The same |
| 10e | Skip Current Pick | "SKIP TURN" had to be typed, though Undo takes a skip back; a space before the 's in whose turn it is | Just the button; no space |
| 10e | Reset Draft | The box to type in had no label (axe `label`); Enter did nothing | Labelled by its instruction; Enter submits |
| 10e | Pause, Undo, Skip, Reset and Start Draft | On a phone, a box over the page | The shared modal, full screen on a phone |
| 11 | Conference page: the copy-ID icon and Enable Royale | As the League page's were: a clickable icon inside the `h1`, and a link to `#` that a double click could send twice (items 4 and 13) | As the League page's are: a button beside the heading, named "Copy Conference ID to Clipboard", and a `.link-button` disabled while its request runs. Looks the same |
| 11 | Conference page: the header and notices | The year select had no name (axe `select-name`); "Conference Manager:" was an h4 holding a value; the expired Plus notice was `role="alert"` of fixed copy, and the manager's message a `b-alert` with an h5 (items 3, 11 and 12) | A hidden "Year" label; a description list; plain alerts, the message's close button disabled while it dismisses; the load error a `b-alert`. Looks the same |
| 11 | Conference page and Conference History | Changing years quickly could show the first year's conference under the second, if its answer came last (item 5) | Only the latest request's answer counts |
| 11 | Conference page: Manager Actions | On a phone it touched the box or table below it; on a wider screen it sat 8px in from the column's edge | A gap below it, and level with the edge |
| 11 | Conference History | Each message's date was an h5 under the h2; every Delete button was named "Delete"; the load error was an unannounced div, and the empty notice a `b-alert` (item 3) | An h3 at the same size; each Delete is named with its message's date, as hidden text; the error a `b-alert`, the notice a plain alert. Looks the same |
| 11 | Conference History | Blank while it loaded (item 7); a line under the last message, with nothing below it; its back link had no arrow, as the League's have | A spinner; no line; the arrow |
| 11 | Every conference modal but Assign Players | On a phone, a box over the page; its errors at the top, away from the button; the ones with a text box ignored Enter | The shared modal, full screen on a phone; errors under the button, scrolled to where they might be off the screen; Enter submits |
| 11 | Invite/Remove Players | Create Invite Link stayed after the second link, though the server refuses a third; every Copy, Delete and Remove Player button had the same name; the instruction was a label for nothing (item 12); the conference manager had a Remove Player button the server always refuses; the table scrolled sideways on a phone | As the League's Invite a Player; the buttons name their link or player; a paragraph; the manager isn't listed; cards on a phone, under a heading of Action on a wider window |
| 11 | Add League, Add New Conference Year, Renew League, Edit Conference Settings | Their text was in a blue box | Plain text |
| 11 | Add League, Edit Conference Settings | A name could be longer than the database holds, and kept its outer spaces; obvious typos: "chose", "a "highly custom" custom" | 150 characters, trimmed; "choose", "conference", as Create Conference has it |
| 11 | Post New Message to Conference | Once ticked, "Show message to users not in conference?" stayed ticked for the next message | Cleared each time it opens |
| 11 | Renew League | Named the conference's active year, not the year being viewed, which is the one it renews for: after adding a new year it named the old one until a league had drafted in the new one | The year being viewed |
| 11 | Renew League | An empty dropdown once every league had been renewed | A notice (Steve to write) |
| 11 | Manage Active Players | The button could be pressed with nothing changed; only the checkbox itself could be pressed | Disabled until something changes; the name works too |
| 11 | Reassign League Manager | All of its text was in an orange box; it offered the league's own manager as the new one | What it does as plain text, what it costs as a warning above the button; everyone but the league's manager |
| 11 | Promote New Conference Manager | Vanished instead of closing, since using it took away the manager's modals | Closes as the others do |
| 11 | Conference page: Manager Actions | Offered Add New Conference Year with no year to start, and the two changes of manager with no one to choose | Each only when it can be used |
| 11 | Assign Players | The unassigned players were a full-width list of tall rows above the leagues, so a drag to the last leagues was a long one; an empty league had almost nowhere to drop a player | They stay in view beside a grid of the leagues, in short rows, each list with its count; an empty league has room |
| 11 | Assign Players, on a phone | Dragging was the only way to move a player, and dragging on a name moved the player instead of scrolling | A dropdown of the leagues on each player |
| 11 | Assign Players | The buttons were at the end of the lists, and worked with nothing changed; the rows' text was too faint (the app's last contrast failure); obvious typo: "allows you assign" | Always in view, and disabled until something has changed; the site's list rows; "allows you to assign" |
| 11 | Assign Players | The server never refused a change to a locked league, though it has a message for it: only the form kept them apart, so one opened before the lock could still change it | Refused, naming the league; locking a league in the form saves what's been moved first |
| 12 | Admin Console | Its ten group headings were h4s under the h1; the local build note was announced as the page loaded (item 3); each item in the two menus was a menu of its own to a screen reader (the library's `role="menu"`) | h2s in sections, at an h4's size; a plain alert; menu items. Looks the same |
| 12 | Admin Console: Merge, Resend Confirmation Email | Their buttons opened the fields but never closed them; Enter did nothing; the IDs stayed after it worked, ready to send again | The button opens and closes a form; Enter submits; cleared once it works |
| 12 | Admin Console: Action Processing | The refresh after changing action processing mode wasn't caught (item 1), and a switch whose refresh failed could show the wrong state; the switches' labels sat lower than the switches | An alert above the switch, which shows what the change did; lined up |
| 12 | Admin Console: Show Snapshots | No orange headings, and creation times as the server sent them ("2026-12-06T04:00:12.345") | The other tables' headings; "12/6/2026, 4:00 AM" |
| 12 | Admin Console: Grant Super Drops | The confirmation box had no label (axe `label`); Enter did nothing; on a phone, a box over the page | Labelled by its instruction; Enter submits; the shared modal, full screen on a phone |
| 12 | Admin Console: Other Jobs | The top of the menu opened under the sticky nav; its headings were Bootstrap's grey for a white menu, 3.3:1 | It stops below the nav and scrolls; Bootstrap's grey for a dark one |
| 12 | Recent Jobs | At 1400px a "CancelledInProgress" or a long-running job made the table too wide, cutting off its buttons | "Cancelled In Progress", as in the filter; it and "so far" wrap |
| 12 | Recent Jobs | The filters' multiselects had no labels (item 11); every Cancel, Details and Logs button had the same name, in a column with no heading | Labelled, hidden, with the words beside them; each names its job; headed Action |
| 12 | Recent Jobs | If another page or filter failed to load, the old jobs stayed under it (item 6); blank until the first load | They go, and only the error shows, though a failed Refresh still keeps them; a spinner |
| 12 | Services | On a phone, a table that scrolled sideways, which a keyboard couldn't (axe `scrollable-region-focusable`) | Each service a card |
| 12 | Services | Blank for the 3 seconds it waits for a service that doesn't answer; every service's log links had the same names | A spinner; each names its service |
| 12 | Support Tickets | A chosen user stayed chosen through the next search, shown only by their ID, so a ticket could be opened for the wrong one; after opening one, the user and issue stayed, ready to send again | A new search clears them, the notice names them, and opening a ticket clears both |
| 12 | Support Tickets, Site Announcements | After one request failed, a later one that worked said nothing, as any error hid the success message: a search's, or the list's after a ticket was opened or an announcement posted | It shows; on Support Tickets each error is beside its own button |
| 12 | Support Tickets | Search could be sent blank; a failed search left the last one's results up (items 6 and 8); Close ticket's form opened below the table, off the screen | Disabled; cleared; it takes the focus |
| 12 | Support Tickets | A user with no leagues had a table of headings alone, as did having no active tickets (item 7); "Open league" had a column with no heading | No table; b-table's own message; the league's name is the link |
| 12 | Site Updates, Home: announcements | A link saved with an address but no label never showed, though Site Announcements listed it | Shown by its address, as there |
| 12 | Action Processing Dry Run | A failed game's name was the link orange on the row's red, about 3:1; each table ended in a rule | White; a margin |
| 12 | Support Tickets, Site Announcements, Pending Discord Game Updates, Action Processing Dry Run | Buttons with the same name on every row or section (item 11), in a column with no heading; Pending Discord Game Updates' headings were h3s under the h1, and its notices and the dry run's were announced (item 3); blank while the first three loaded | Each names its row or section; headed Action; h2s, a little larger; plain alerts; spinners |
| 12 | Master Game Creator | Once a game was created, Submit could send it again, which the server refused with an error | Disabled until something changes (Steve) |
| 12 | Master Game Creator, Master Game Editor | An error from Submit or Parse Estimated was at the top of a long form, off the screen, so the button seemed to do nothing | Beside the button |
| 12 | Master Game Editor | Another game in the URL kept the old game until the new one loaded, or for good if it failed, and kept Minor Edit ticked, so the next edit wouldn't go to Discord (items 6 and 9); leaving the page loaded the game again | Cleared first; it loads only when the game changes |
| 12 | Master Game Editor | Open to anyone signed in, though only a fact checker's requests work there | For the admin pages' roles, as the others are |
| 12 | Master Game Requests, Change Requests | A refusal stayed up under the next request chosen (item 9); choosing another while one was being sent reported the wrong one, or dropped the new choice; a refused response to a change request showed above the list, its form below it | Cleared; not until it's sent; beside the form |
| 12 | Master Game Creator | "(Settings)" couldn't be reached with a keyboard (item 13); Copy gave no sign that it had worked | A button; a toast |
| 12 | Master Game Creator, Master Game Editor | The tag box had no label (item 11), under a Tags heading; the form was narrower than the page | Labelled as the other fields are; the page column's width |
| 12 | The four master game pages | Buttons with the same name on every row, under headings with no text; h3s under the h1; blank while they loaded; "View master change game requests" and "GeneratedSQL" | Each names its request; headed Action; h2s, a little larger; spinners; "View master game change requests" and "Generated SQL" |
| 13 | How to Play, Not Found, Admin Console, Advanced Game Stats, Recent Master Game Changes, Most Desired Reviews, Action Processing Dry Run Results | No line under the title, as most pages have | The line, from `.page-header`; How to Play's intro sits between two lines, as About's does |
| 13 | Public Leagues | No line under the title; the year select touched the top nav | The line, under both; the select centred on the title, so 5px lower on a desktop |
| 13 | Master Games, Conference | The year select touched the top nav; the space above the line was 24px or 26px, 16px on other pages | The select centred on the title, 5px lower on a desktop; the line 16px below the header on both |
| 13 | Conference, where the year select doesn't fit beside the name | The links (Conference History, View Royale Group, Enable Royale) came between the name and the select | The select, then the links |
| 13 | League | The Follow button and year select at the top of the title's row; the space above the line was 24px where the league has no conference | Centred on the title, or on the two names where the year has its own; 16px, as on other pages. A league in a conference with one name otherwise looks the same |
| 13 | The seven admin pages with an Admin Console button | The button, and on two pages a button to the requests, on a row of their own between the title and the line | Links under the title, "← Back to Admin Console" first, as the league pages' back links are |
| 13 | League History | Both downloads in the header; the CSV, which has only the bid and drop results, was offered when there were none | The CSV beside Detailed Bid/Drop Results, the JSON at the end of the page |
| 13 | League All Time Stats | The ZIP download in the header; no way back to the league | At the end of the page, also where there are no stats yet; "← Back to League", to its active year, as Home's links are |
| 13 | Master Game Editor | Generate SQL among the header's navigation, its result above the game's name | Beside View full details, its result under it |
| 13 | Edit League, Manage Drafts | A screen reader read out the back link's arrow | Hidden from it, as on the other pages |
| 13 | About | With no Patreon donors to list, or while they loaded, two lines one under the other | One; each line belongs to the section below it |
| 13 | Discord Bot: the commands | 20px between each line and its command's heading | 16px, as at every other line; the static pages' other lines look the same |
