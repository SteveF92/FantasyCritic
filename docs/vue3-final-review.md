# Vue 3 final review

In progress. Stopped partway on 2026-12-07 at a usage limit.

## Done

- Build, unit tests (.NET and Vitest), type-check, lint, format and the Linux web image: all pass.
- Integration tests: 353 pass, 21 fail. 13 say the counter pick deadline has passed. `LastCounterPick_AutoSkipped_DraftCompleted` is
  probably the same cause, not confirmed. 7 are `PickupBidSlotTests`' setup: it overrides a game's tags with the ones it already has.
- UI suite on bootstrap-vue-next 1.2.3: 213 of 215 pass, 10e to 13 included.
- Screenshot compare against `06d645550`: ran, 322 captures changed. The images haven't been looked at. axe is clean on 305 of 306 scans.

## Left

1. `AddALeagueThenAssignAndLockPlayers` fails every time, at the first drag or at the one after unlocking. Not known yet whether
   the page or the test is at fault.
2. Support Tickets at 375px: its leagues table scrolls but can't be reached by keyboard (axe `scrollable-region-focusable`).
3. `PickupBidSlotTests`: have `SlotTestHelpers.GetTaggedGamesAsync` skip a game that already has the tags.
4. `RouteSmokeTests`' League, Conference and admin pages are written but not committed; they fail only on item 2.
5. bootstrap-vue-next 1.4, in its own commit, then the UI suite and compare again. Dropped if anything gets worse.
6. The other reviewers' reports, the cross-examination, reproducing what survives, the fixes, and a last run of every test.

## Findings so far, none verified

From three of the twelve reviewers (Opus on areas A, B and F), by reading code only. Not yet checked against the plans, so some
may be deliberate. Full reports are in `.worktrees/review-reports/`, which git ignores.

| ID | Severity | Claim |
|---|---|---|
| OB1 | High | After Start New Year, changing Total Number of Games replaces the league's special slots with a preset's |
| OF1 | High | Links in a tab left open over a deploy do nothing until a refresh. Steve has already decided to leave this |
| OA1 | Medium | After following a publisher's link in the standings, the first Back does nothing |
| OA2 | Medium | One failed refresh leaves the League page's error up until a reload |
| OA3, OB9 | Medium | No Start New Year for a year open only to beta users. Already deferred in the page pass plan |
| OB2 | Medium | Saving a one-draft league that has bids off turns them on (also in production) |
| OB3 | Medium | A One Shot league's manager can't turn on trades, drops or bids. May be deliberate |
| OB4 | Medium | Edit Publishers hides a drop count when the league's limit is 0, so an extra drop can't be granted |
| OB5 | Medium | A league already outside the new settings limits can't save any setting, and no field says why |
| OF2 | Medium | The Admin Console reports success when a request never reached the server |
| OA4 | Low | Touching a form during its request throws away the answer; a trade can be proposed twice |
| OA5 | Low | A logged-out visitor can't close a public manager's message |
| OA6 | Low | The "no scheduled date" notice shows to managers in finished years |
| OA7 | Low | Start New Year shows to conference leagues' managers, whom the server refuses (also in production) |
| OA8 | Low | Forms say nothing when the connection fails (also in production) |
| OB6 | Low | A draft name cleared while creating a league is saved blank |
| OB7 | Low | Renewing a multi-draft conference hides its draft settings and the link to Manage Drafts |
| OB8 | Low | Skip Current Pick stays disabled after a connection failure |
| OB10 | Low | Create League preselects the older year when two are open |
| OB11 | Low | A manual score of 0 can't be removed (also in production) |
| OF3 | Low | Saving Edit League from a tab opened before the deploy turns off "counter picks must be from this draft" |
| OF4 | Low | The Royale API shows that a rival's hidden game releases within a week |
| OF5 | Low | Refresh during a site announcement post discards its result |
| OF6 | Low | Old URLs typed all in lowercase reach Not Found |
| OF7 | Low | Admin pages don't open in browsers without `Set.prototype.intersection` |
