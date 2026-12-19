# Master Games List: a shorter filter panel

After the filter work in `master-games-filters-plan.md`, the panel above the Master Games table has four groups stacked
one above the other: the page's league and release options, name and release date, tags, then sort, page size and
pagination. On a laptop the table starts below the fold, and on a phone it is two or three screens down. These steps
bring the table back up, one commit each, stopping for review after each.

The site's words are written by a human (see CLAUDE.md), so any new label, button or message goes in as `STEVEWRITES`
until it has wording.

## 1. Tighten the layout

- From xl up, name, release date and tags share one line. Below xl the layout stays as it is: name and dates share a
  line from md, and tags take their own. (Step 3's column replaces the xl line.)
- Sort, page size and the top pagination leave the panel for a slim toolbar on top of the table, with each label beside
  its control instead of above it. The divider between the panel's two halves goes.
- The count and Reset Filters line takes up room only while a filter is set.
- The table's `sticky-header` scroll box was 1000px tall, more than most screens, so the page and the table each
  scrolled and the header stuck only inside the box. It becomes the height of the window, so once the table is scrolled
  to, it fits the screen and its header stays in view.
- No words change, and the controls keep their labels and ids, so the UI tests find them as before.

## 2. A collapsible filter panel

- The panel starts closed as one line: a button that opens it, the filters that are set as small chips that each
  remove their filter, the count, and Reset Filters.
- Opened, it shows the panel from step 1, the page's league and release options included.
- The page's own options get chips too, through a slot beside the `context` one, so a Plus user can see which league
  is chosen with the panel closed.
- A URL with filters opens with the panel closed and the chips showing what is applied.
- The button's words and the chips' remove buttons' screen-reader names are `STEVEWRITES`; each chip shows only words
  the page already shows (the tag's name, the name searched for, a date, the radio's own label).

As built: the button is Search & Filters. The chips are `components/generic/filterChip.vue`, labelled `Name: …` and
`Release Date: from – to`, with a × named `Remove …` after the tag badge's own; the tags use the tag badges, and with
two or more tags the ALL/ANY choice sits among the chips, ready to change. The page's eligibility, taken and unreleased
words are written once and used by both the control and its chip.

## 3. The filters beside the table on wide screens

- From xl (1200px) up, the panel is an 18rem column to the left of the table, always open: no toggle and no chips, the
  count and Reset Filters at its top.
- Below xl it is step 2's collapsible panel, unchanged. One template serves both: a `filtersBeside` media query keeps
  the panel open and hides the toggle and chips, a grid puts the panel and the table side by side, and CSS for the
  column only sets one control to a line (the page's own options included), the two dates one above the other, and the
  tag selector at the column's width with the ALL/ANY choice under it.
- The autocomplete keeps its chips to 70% of the field and cuts off the rest, so in the column the chosen tags get a
  row of their own above the typing space and a long name wraps. If that override of its CSS proves fragile, show the
  chosen tags as badges under the field instead.
- The column isn't sticky: it starts level with the table, whose scroll box is the window's height, so both are in view
  once scrolled to. A sticky column would need its own scroll for a Plus user with a league chosen, which could clip
  the tag selector's dropdown.
- This replaces step 1's one line of filters from xl, which the column takes over.
- The league page's `sidebarLayout` is the same idea at a larger scale: one set of markup, in place from lg and a sheet
  below it.

Tests: the helper that opens the panel skips the toggle when the filters are beside the table (Playwright's default
window is 1280px wide), and the chip test sets a window narrower than xl.

## Open questions

- Choosing ANY and then removing tags until fewer than two are left keeps `match=any` in the URL, so the count and Reset
  Filters show with nothing visibly filtered. Reset the choice to ALL when fewer than two tags are left?
- Step 3 or not: the sidebar uses a wide screen better, but means two layouts to check whenever the panel changes.

Possible later: on a phone, the opened panel as an offcanvas drawer instead of pushing the table down.
