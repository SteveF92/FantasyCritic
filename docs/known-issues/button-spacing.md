# Button spacing

Found 2026-12-05, in the client refresh's page pass (family 10a, `draftReadinessBanner`). Left for later.

## The problem

Every button gets a 5px right margin from one global rule in `_site.scss`:

```scss
.btn:not(.nav-link) {
  margin-right: 5px;
}
```

That margin is the only thing spacing buttons that sit side by side, and it spaces them in one direction only:

- **Buttons that wrap touch.** When a row of buttons wraps onto a second line, nothing separates the lines, so the
  buttons sit edge to edge. The League page's not-ready draft banner shows it on a phone: Set Draft Order sits directly
  on top of Manage Drafts.
- **A centred button is off centre.** The margin counts toward the button's width, so a centred button sits 2.5px left
  of centre.
- **A right-aligned button stops short.** It ends 5px before the edge it's aligned to.
- **Modal footers get it twice.** Bootstrap already spaces footer buttons with its own margin (`--bs-modal-footer-gap`),
  and the 5px is added on top of it.
- **Text after a button** gets the 5px as well, whether or not it needs it.

Nothing in the app overrides the rule, so every button in every page, modal and table has it.

## Where

Counted 2026-12-05 with a rough scan for buttons and dropdowns that sit beside each other in a template. It misses
rows whose buttons are split up by other elements (a `v-if` span around one of them, buttons in separate table cells),
so it's a floor, not a full count: about 60 rows in 29 files.

| File | Rows |
|---|---|
| `pages/admin-console.vue` | 17 |
| `components/admin/recentJobsTable.vue` | 4 |
| `pages/league.vue` | 3 |
| `pages/manage-drafts.vue` | 3 |
| `components/league/tradeSummary.vue` | 3 |
| `pages/master-game-creator.vue` | 3 |
| `pages/master-game-editor.vue` | 2 |
| `components/league/modals/editDraftOrderForm.vue` | 2 |
| `pages/admin-site-announcements.vue` | 2 |
| `pages/game-changes.vue` | 2 |
| `components/conference/modals/assignPlayers.vue` | 2 |
| `components/league/modals/bidGameForm.vue` | 1 |
| `components/conference/conferenceManagerActions.vue` | 1, of 12 buttons |
| `pages/royale-publisher.vue` | 1, of 4 buttons |
| `pages/publisher.vue` | 1 |
| `components/league/draftReadinessBanner.vue` | 1 |
| `components/league/gameTables/gameNameColumn.vue` | 1 |
| `components/league/modals/gameQueueForm.vue` | 1 |
| `components/league/modals/invitePlayerForm.vue` | 1 |
| `components/league/modals/manageEligibilityOverridesModal.vue` | 1 |
| `components/league/modals/playerDraftGameForm.vue` | 1 |
| `components/conference/modals/invitePlayers.vue` | 1 |
| `components/royale/modals/royaleGroupInviteLinksModal.vue` | 1 |
| `components/topNavBar.vue` | 1 |
| `pages/conference.vue` | 1 |
| `pages/critics-royale.vue` | 1 |
| `pages/league-history.vue` | 1 |
| `pages/master-game-change-request.vue` | 1 |
| `pages/master-game-request.vue` | 1 |

About 20 full-width (`w-100`) buttons, mostly in the League page's modals, carry the margin too, though it doesn't show
on them.
