# Master Games List filters: follow-up plan

The Master Games List filters were reworked in `4fcc25e6b` (name search, tag selector with all/any, release date picker,
rearranged panel). These are the follow-ups, one commit each, stopping for review after each.

The site's words are written by a human (see CLAUDE.md), so any new label, button or message goes in as `STEVEWRITES`
until it has wording.

Done 2026-12-18: steps 1 to 4 are commits ff33409b7, b9b2f69ec, df2e8b5b1 and c2e3ffc77. The UI tests for them are written
and build, but haven't been run: this machine has no Chrome for Playwright. Run
`scripts/Run-UiTests.ps1 -Filter "FullyQualifiedName~MasterGamesTests"` before relying on them.

## 1. Filters in the URL, and a table size that follows the window — done (ff33409b7)

- The table's filters (name, tags, all/any, release date) are kept in the page's query string, for example
  `/games?name=zelda&tags=NewGame,Remake&match=any&date=2027-03-01`. A default is left out, so an unfiltered list is
  plain `/games`.
- The URL is replaced, not pushed, so filtering adds no history entries: Back still leaves the page, and coming back to
  it, or reloading it, restores the filters.
- A query string that changes while the page is open, as when the Games link in the menu is followed from a filtered
  list, sets the filters to match.
- Changing the year or the league reloads the table, which used to drop its filters. It now reads them back from the URL.
- Unknown tags and malformed dates in the URL are ignored.
- `tableIsSmall` read the window's width once; it becomes `useMediaQuery`, so the table follows a resize or a rotation.

Tests: unit tests for reading and writing the query; a UI test that the filters go into the URL and come back on reload,
and that a URL with filters opens filtered.

## 2. Release date as a range — done (b9b2f69ec)

- Two date pickers, from and to, in place of the single date. A game matches when its release window overlaps the range
  (a released game when its release date falls in it). Either end may be left empty.
- The URL keys become `from` and `to`; `date` goes.
- Labels: `STEVEWRITES`, since worded as the screen-reader names From Date and To Date. The dates sit under one
  Release Date label with a dash between them.
- To make room, the tags took a line of their own from md up, with the name and the dates sharing the line above.

## 3. Result count, empty state, and Clear Filters — done (df2e8b5b1)

- A count of the games shown out of the games in the list.
- A message in place of the empty table when no game matches.
- A button that clears every filter, shown only while one is set.
- All three use `STEVEWRITES` until worded.

As built: the count shows only while a filter is set (Matching Games: n / total), and the button is Reset Filters. A
list that is empty to begin with, as for a year with no games yet, keeps its empty table rather than the message.

## 4. One panel for all the filtering — done (c2e3ffc77)

- The Plus league options (View Games for League, the eligibility and taken radios, Clear League Filter) and Show only
  unreleased games move into the filter panel as a group of their own, above or beside the table's filters.
- Only where they sit changes: which games the league context fetches, the Plus check, and the filters' logic stay as
  they are, and `AnotherYearClearsTheChosenLeague` keeps passing unchanged.

As built: the page passes them to `masterGamesTable` through a `context` slot, at the top of the panel. The table now stays
mounted while the page fetches a new list, with a `loading` prop putting a spinner in the table's place, so the chosen
league and the filters stay on screen.
