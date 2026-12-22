# Button spacing

**Status: done** (confirmed 2026-12-22). The Vue 3 site is live in production.

Settles the known issue `known-issues/button-spacing.md`, deleted in step 6: every button's global 5px right margin is
the only thing spacing buttons that sit side by side, so wrapped rows touch, centred and right-aligned buttons sit
off, and modal footers get the space twice.

## The approach

**The container spaces the buttons, not the buttons themselves.** A new class in `_site.scss`:

```scss
// Buttons side by side. The gap is Bootstrap's between modal footer buttons, so rows in a body and a footer match.
.button-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
}
```

- **Rows** of buttons and dropdowns get a `.button-row` around them. Where a row shares its element with text (an
  alert with a sentence and two buttons), the buttons get a `div.button-row` of their own rather than the alert
  turning into a flex box.
- **Alignment** comes from Bootstrap's utilities on the row: `justify-content-center`, `justify-content-end`.
- **One class, not `d-flex flex-wrap gap-2`** on each row: about 60 rows would repeat three utilities, and the gap
  would have no one place to change, as the corner radius has in `$btn-border-radius`.
- **`btn-toolbar`** (League's accept or decline invite) becomes a `.button-row`. Bootstrap's toolbar is for button
  groups and has no gap.
- **The 32 ad hoc margins on buttons** (`mx-2`, `ms-2` and the like): a button in a row loses its margin. A lone
  button after text keeps only the side that faces the text (`ms-2`), so nothing follows it.
- **Modal footers** need nothing: once the global margin goes, Bootstrap's own footer gap is the only space.
- **Full-width buttons** (`w-100`) need nothing.

The page pass gets a settled pattern for it, so families 10 to 12 use `.button-row` for any row they touch after
this.

## Steps

Each step: type-check and lint, Compare-Screenshots on the step's pages at desktop and phone sizes, commit alone,
then stop for review. The UI suite runs once, after step 6.

While steps 2 to 5 run, the global rule skips buttons in a row, so each step's screenshots show only the rows it
converted and the rows not yet converted look as they do now:

```scss
.btn:not(.nav-link, .button-row > *) {
  margin-right: 5px;
}
```

1. **Add `.button-row`** and the transitional `:not` above. No row uses it yet, so nothing changes on screen.
2. **League pages:** `league.vue` (with its `btn-toolbar`), `draftReadinessBanner`, `tradeSummary`,
   `gameNameColumn`, the league modals (`editDraftOrderForm`, `bidGameForm`, `gameQueueForm`, `invitePlayerForm`,
   `manageEligibilityOverridesModal`, `playerDraftGameForm`), `manage-drafts`, `publisher`, `league-history`.
3. **Admin pages:** `admin-console`, `recentJobsTable`, `admin-site-announcements`, `master-game-creator`,
   `master-game-editor`, `game-changes`.
4. **Conference and Royale:** `conference.vue`, `conferenceManagerActions`, `assignPlayers`, `invitePlayers`,
   `critics-royale`, `royale-publisher`, `royaleGroupInviteLinksModal`.
5. **The rest:** `topNavBar`, `master-game-change-request`, `master-game-request`.
6. **Remove the global rule.** Compare-Screenshots on every page shows whatever the scan behind the known issue
   missed (rows split by a `v-if` wrapper or across table cells, text after a button); each gets a row or a
   one-sided margin. Then the full UI suite, and the known issue is closed: delete
   `known-issues/button-spacing.md`, and in the page pass plan move the entry from "To settle" to "Settled".

The file lists in steps 2 to 5 come from the known issue's scan, which is a floor. A step that finds another row in
its area converts it too.
