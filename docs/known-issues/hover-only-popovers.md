# Popovers that only open on hover

Found 2026-12-03, in the client refresh's page pass (families 3 and 4). Left for later.

## The problem

About 50 popovers explain or name an icon or a badge, and only a mouse can open them. The icon or badge they hang
on isn't focusable, so:

- **A keyboard can't reach them.** Tab never stops on the icon, so the popover never opens. Most of them are written
  `v-b-popover.hover.focus`, but the `focus` trigger does nothing on an element that can't take focus.
- **A touch screen barely can.** A tap opens one only where the browser happens to treat the tap as a hover.
- **A screen reader gets nothing.** The icons are decorative SVGs with no name, so the information isn't there at all
  without the popover, and the popover isn't tied to anything a screen reader can land on.

So the information in them is mouse-only (WCAG 2.1.1, Keyboard). Where the icon is the only sign of a status (a game
that won't release, a counter pick, a reigning champion), that status is mouse-only too.

axe doesn't flag any of this, so the page pass's clean scans don't show it.

## Where

Counted 2026-12-03. Find them with `v-b-popover` and `<template #target>` in `src/FantasyCritic.VueClientApp/src`.

| File | Popovers | What they explain |
|---|---|---|
| `components/league/gameTables/gameNameColumn.vue` | 15 | A game's status icons: unlinked, will not release, early access, delay in contention, counter picked, drop blocked, notes, needs an OpenCritic page or more reviews, manually scored, ineligible, invalid or empty counter pick |
| `components/league/gameTables/slotTypeBadge.vue` | 4 | The REG, DRP, CPK and FLX slot badges |
| `pages/conference.vue` | 4 | The copy-ID icon, and the primary league, your league and drafting icons |
| `components/home/leagueTable.vue` | 4 | One Shot and Multi Draft icons, and the archive buttons |
| `components/conference/modals/assignPlayers.vue` | 3 | The lock and unlock buttons, and the draft-started lock |
| `pages/royale-publisher.vue` | 3 | Hidden games and actions, and "What does this mean?" on an ineligible game |
| `components/league/activeBids.vue` | 2 | The CPK badge, and "This bid will fail!" |
| `components/games/masterGameDetails.vue` | 2 | Minimum and Maximum Release Date |
| `components/games/masterGameYearStats.vue` | 2 | Peak Hype Factor |
| `components/league/modals/bidGameForm.vue` | 2 | Conditional drop, and allowing an ineligible game |
| `components/league/possibleMasterGamesTable.vue` | 2 | Likely to be ineligible, and last chance to bid |
| `pages/critics-royale.vue` | 2 | Reigning and previous champion crowns |
| `pages/league.vue` | 1 | One Shot mode |
| `components/league/gameTables/playerGameTable.vue` | 1 | Projected Points |
| `components/league/gameTables/minimalPlayerGameTable.vue` | 1 | The rounding warning |
| `components/league/leagueYearStandings.vue` | 1 | The reigning champion crown |
| `components/league/modals/currentBidsForm.vue` | 1 | Allowing an ineligible game |
| `pages/home.vue` | 1 | A league that hasn't started its draft |
| `pages/public-leagues.vue` | 1 | A league that hasn't started its draft |

They come in three kinds:

1. **Explanations:** a paragraph or more about what an icon or badge means (most of them).
2. **Names:** the popover is just the icon's meaning in a few words ("Reigning Champion", "One Shot League").
3. **A control's name:** the archive buttons on Home, the lock buttons in Assign Players and the copy-ID icon on the
   Conference page. The archive and lock buttons are named for screen readers already (`aria-label`), but their
   popovers hang on the icon inside the button, so focusing the button doesn't open them. The Conference copy-ID icon
   isn't a button at all, which the page pass already lists under the Conference pages. The League page's became a
   named button in 10b, with its popover on the button, so focus opens it.

The tag badges and the master game popover had the same problem and were fixed in family 1 of the page pass
(`masterGameTagBadge`, `masterGamePopover`).
