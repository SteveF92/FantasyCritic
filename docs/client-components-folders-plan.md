# Organize the client app's components folder

Done 2026-11-29: steps 2 to 6 are commits 08a738791, 1b4db8dd8, 3094ea469, dcb22b4b7 and the docs commit
after them.

## Context

`src/FantasyCritic.VueClientApp/src/components/` has 61 components loose at the top level, plus
`modals/` (58 files, with 10 more in `modals/conference/`), `gameTables/` (9) and `gameStats/` (2).
You can't tell from the folder which components are generic, which are shared Fantasy Critic pieces,
and which belong to one page. This sorts them by where they're used:

1. `generic/`: knows nothing about Fantasy Critic.
2. `shared/`: Fantasy Critic components used by more than one page group.
3. One folder per page group, each with its own `modals/` where the group has modals.
4. Top level: only the app shell that `App.vue` mounts.

Files only move. The only code edits are import paths. Use `git mv` so history follows each file.
The plan goes to `docs/client-components-folders-plan.md`, committed before the first move.

The placements below come from grepping every importer. All but two imports are `@/components/...`;
`masterGameTagSelector.vue` and `recentJobsTable.vue` import `./multiselect.vue`, which becomes `@/`.

## Target layout

**Top level** (App.vue only): `topNavBar`, `footerModule`, `toastHost`.

**`generic/`**: `collapseCard`, `countdown`, `dateInput`, `loadingSpinner`, `multiselect`, `toggleSwitch`.

**`shared/`**:
- `masterGamePopover`, `masterGameSummary`, `masterGameTagBadge`, `masterGameTagSelector`
- `gameSearchBox` (league modals, royale purchase), `statusBadge` (league and royale tables)
- `gameNews` (home, league), `siteAnnouncementsWidget` (home, site-updates)

**`leagueSettings/`** (create-league, edit-league, create-conference, manage-drafts, and the options
modal that leagueActions and master-game-creator open): `DraftCreationSettings`,
`leagueCreationPresets`, `leagueYearSettings`, `leagueTagSelector`, `specialGameSlotSelector`;
`modals/leagueOptionsModal`.

**`leagueAllTimeStats/`** (league-all-time-stats): `hallOfFameGame`, `hallOfFameSection`.

**`league/`** (league, league-history, publisher, manage-drafts):
- `activeBids`, `bidCountdowns`, `draftReadinessBanner`, `draftStatusHeader`, `leagueActions`,
  `leagueGameSummary`, `leagueYearStandings`, `specialAuctionInfo`, `possibleMasterGamesTable`,
  `possibleCounterPicksTable`
- From league-history: `tradeSummary` and `leagueActionSet`. The admin dry run results page imports
  `leagueActionSet` from here.
- `gameTables/`: everything now in `gameTables/` except `masterGamesTable` (`gameNameColumn`,
  `minimalPlayerGameSlotRow`, `minimalPlayerGameTable`, `playerGameTable`, `publisherCoverView`,
  `publisherCoverViewSlot`, `searchSlotTypeBadge`, `slotTypeBadge`)
- `modals/`: the 50 league modals now in `modals/` (everything there but the royale ones and
  `leagueOptionsModal`), including `createPublisherForm`, `draftCompleteModal` and `startDraftModal`,
  which `league.vue` imports directly

**`conference/`**: `conferenceManagerActions`, `conferenceYearStandings`; `modals/` takes the 10 files
from `modals/conference/`.

**`royale/`**: `criticsRoyaleInfo`, `royaleGroupsWidget`, `royalePodium`, `royalePublisherGraph`,
`possibleRoyaleMasterGamesTable`; `modals/`: `createRoyalePublisherForm`,
`royaleChangePublisherIconForm`, `royaleChangePublisherNameForm`, `royaleChangePublisherSloganForm`,
`royaleGroupInviteLinksModal`, `royalePurchaseGameForm`, `sellRoyaleGameModal`.

**`home/`** (the signed-in home page): `conferenceTable`, `leagueInviteTable`, `leagueTable`,
`topBidsAndDropsWidget`.

**`info/`** (the public pages: index, about): `homeFAQ`, `siteCounts`.

**`games/`** (games, master-game, master-game-change-request): `masterGameDetails`,
`masterGameYearStats`, `masterGamesTable`.

**`gameStats/`** (advanced-game-stats): stays where it is.

**`admin/`** (admin-console): `recentJobsTable`, `serviceMonitor`.

`modals/` and `gameTables/` end up empty and go away.

### Judgement calls in this layout

- `toastHost` stays at the top level with the nav and footer: it's part of the app shell, only
  `App.vue` mounts it, and it reads the toast store.
- `leagueSettings/` is its own top-level group because the conference pages and master-game-creator
  use it as well as the league pages. `leagueOptionsModal` sits in its `modals/` so every modal lives
  in a `modals/` folder, even though it's the only one there.
- league-history has no folder of its own: everything it imports is also used elsewhere, so its
  components stay in `league/`.
- `gameSearchBox` knows nothing about the API, but it says "Game Name" and "Search Game", so `shared/`.
- `gameStats/` keeps its name and place, so the add-advanced-stat skill and rule stay correct.

## Tests and docs

- `tests/components/` mirrors the new folders (`tests/components/generic/loadingSpinner.test.ts`, etc.),
  moved with `git mv`.
- Update the paths in `CLAUDE.md` and `.cursor/rules/fantasy-critic-frontend.mdc` (both name
  `components/multiselect.vue`). Dated plans and specs under `docs/superpowers/` stay as written.
- Add the folder rules to `CLAUDE.md`'s Frontend section and the frontend `.mdc`, in a few lines: where
  a new component goes, and that a component moves when its importers change group.

## docs/client-refresh-plan.md

Its only component path is `components/multiselect.vue` (line 44, in Decisions so far), which becomes
`components/generic/multiselect.vue`. After the last step, also add:

- **Decisions so far:** the folder layout in a few lines (generic, shared, one folder per page group with
  its own `modals/`, only the app shell at the top level), pointing at this plan for the full list.
- **Step 7 (shared components):** new shared components go in `generic/` or `shared/` by whether they
  know about Fantasy Critic. `loadingSpinner` is in `generic/` and `gameSearchBox` in `shared/`.
- **Step 11 (page families):** the page families now match the component folders, so a page pass takes
  in that group's folder and its modals. When a page pass moves a component's last outside importer,
  move the component too.

## Steps

One commit per step; stop for review after each.

1. **Commit the plan** to `docs/client-components-folders-plan.md`.
2. **`generic/` and `shared/`**, with their tests and the `CLAUDE.md` / `.mdc` path updates.
3. **`leagueSettings/`, `leagueAllTimeStats/` and `league/`**: the settings components and options
   modal, the hall of fame pair, then the league components, `gameTables/` and `modals/`.
4. **`conference/` and `royale/`**, which empties `modals/`.
5. **`home/`, `info/`, `games/`, `admin/`**, which empties `gameTables/` and leaves only the three shell
   components at the top level.
6. **Docs:** the `docs/client-refresh-plan.md` additions above, the folder rules in `CLAUDE.md` and the
   `.mdc`, and this plan marked done.

Each step: `git mv` the files, then rewrite every `@/components/<old>` import to its new path across
`src/` and `tests/`.

## Verification (each step)

In `src/FantasyCritic.VueClientApp`:

- `npm run type-check`: a missed import fails here.
- `npm test`
- `npm run build`: catches anything type-check doesn't, such as a template-only import.
- `scripts/Format.ps1 -Check` from the repo root (import order may shift).
- A grep for any import of an old path, to confirm none is left.

After the last step, `scripts/Compare-Screenshots.ps1` against the commit before step 2 should report
no changes. It needs the seeded DB, so check which database Web points at first.
