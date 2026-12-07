# Vue 3 final review

The check of `vue3-migration` before it ships, on 2026-12-06 and 07: the plans read for anything missed, every test run, and
an adversarial review by Fable and Opus.

**How the review went.** The client was split into six areas, and each model reviewed each area on its own, from the code
alone: the new client, production's Vue 2 one, the server and the libraries, but not our plans. Then each tried to
disprove what only the other had found. What survived was checked against the plans and, where it depends on
data, counted in the local production snapshot. The reports are in `.worktrees/review-reports/`, which git ignores.

IDs: A is the League page, B the manager and settings, C Royale and Conference, D the other public pages, E the shared code,
F admin, server and build. F or O before the letter is the model that found it.

## Look at again after release: Edit League after Start New Year

Steve wants another look at this page once it's deployed. What to know:

- **What was wrong** (FB1, OB1, high; both models). Starting a new year opened Edit League with `?freshSettings=true`. With it,
  each change to Total Number of Games replaced the special slots copied from last year with the Standard preset's,
  without saying so, and Confirm Settings saved them. A league with no special slots got some. Production never set the query: the TypeScript
  conversion's step 10 found the page reading it and nothing setting it, and set it.
- **Who it would have reached.** 1,705 of the snapshot's 3,666 leagues for 2026 have special slots, and the last years opened
  between 7 and 12 December.
- **Fixed** (Steve, 2026-12-07) by not using it: Start New Year, for a league or a conference, opens the page as any other edit does. That also
  brings back a renewed multi-draft conference's link to Manage Drafts (OB7).
  `LeagueSettingsTests.ChangingTheNumberOfGamesKeepsTheSpecialSlots` covers it.
- **To decide then:** what the number of games should do to special slots in a new year, if anything. Only the create pages
  recompute them now.
- **Also on that page**, not changed:
  - A One Shot league's manager can't turn on bids, trades or drops: those sections are hidden, where production showed them
    (OB3). The create page says settings can be changed later.
  - A league already outside the new limits can't save anything, and no field says why (OB5, FB5, FF6). In the
    snapshot that's one league for 2026 with a minimum bid over 100, two whose drafts add up to more games than their roster (FB4), and none with
    more counter picks than games.
  - Clearing the Counter Pick Deadline, or emptying a drop limit and then ticking Unlimited, is refused with a raw
    validation message (FB8, also in production).
  - Saving a league with one draft and bids off, that isn't One Shot, turns bids on (OB2, FB6, also in production). The snapshot has none for 2026.

## For Steve to decide

Confirmed by both models, or by one and not disproved by the other. Not fixed, because each changes a rule we wrote down, the
server, or words on the site.

| IDs | Severity | What | Suggestion |
|---|---|---|---|
| OE4, FE5, OA8, OB8, OE3, FE2 | Medium | A request that never reaches the server shows nothing: `getApiErrorMessage` rethrows it, by design. A draft pick on a bad connection looks ignored, Skip Current Pick stays disabled, Move Games drops the arrangement, Home's spinner never ends. If it's the site's first requests that fail, every page is blank. Mostly the same in production, but not for joining by link, cancelling a drop, Manage Drafts, Enable Royale or the blank site | Log it to the console and show the caller's fallback message. For the blank site, a message from you |
| FA3 | Medium | Someone already on the League page when the draft starts gets no live updates until they reload (also in production) | Connect before a draft too. The hub turns those connections away, so it's a server change as well |
| FB7 | Medium | "Only allow bids before next scheduled draft" still applies, hidden, after bids are turned off, and refuses watchlist adds and manager claims (also in production; no 2026 league in the snapshot). With bids on, it also stops players adding the next draft's games to their watchlist | Ignore it when bids are off, and don't apply it to the watchlist |
| OC4 | Medium | Assign Players can't move someone with a publisher to Unassigned: the whole save fails with a general message (also in production) | Refuse it by name, in your words |
| OC5 | Low | Assign Players saves every league's whole list as it was when the page loaded, so it removes anyone who joined since (also in production) | Refresh when the modal opens |
| OC2, FC2 | Low | Someone in a locked league who was unticked in Manage Active Players blocks every Assign Players save. Ticking them again fixes it, but the message doesn't say so | Leave people the modal can't show out of the comparison |
| OE2, OA4 | Low | In the bid, drop, claim, draft, auction and override forms, going back and choosing another game before the answer arrives loses the answer: it worked, but no toast and no refresh. Propose a Trade, where it could send two, is fixed | Have `useRequest`'s `reset` leave a request in flight alone, with another way to abandon one |
| OF4, OC7 | Low | The Royale API says a rival's hidden game is locked, so that it releases within a week. No page shows it | Send `Locked` only with the fields beside it |
| OF3, FF3 | Low | Saving Edit League from a tab opened before this release turns off "counter picks must be from this draft" | Ship at a quiet time, or put the server's default back for a while |
| OE5, FE7 | Low | If the draft page's first live connection fails, it isn't tried again (also in production) | Retry it |
| OA7 | Low | Start New Year shows for a conference's league, where the server always refuses it (also in production) | Hide it, unless the refusal is a useful signpost |
| OB10 | Low | Create League starts on the first open year, the old one if two are open, which December could bring | Start on the latest |
| OB4, FB2 | Low | Edit Publishers hides a drop count whose limit is 0, so a manager can't grant one with -1. No publisher in the snapshot has that | Leave it, as you chose |
| FD6 | Low | Games offers visitors Top Bids/Drops, which sends them to log in (also in production) | Make the page public, as its API is |
| FB4 | Low | Edit League refuses to save while the drafts add up to more games than the roster, which the server allows | Check it only on the create pages |

Already settled, so left alone: links in a tab left open over a deploy (OF1, OE1, FE1, FF2; a refresh fixes it), a year open only
to beta users (OA3, OB9, FB3; deferred in the page pass plan), Master Games clearing its search when the list
changes (OD3, FD2), and someone in two of a conference's leagues (OC3).

Too small to act on: standings keep their sort when the first draft ends (FA5), leaving Critics Royale mid-load can change the
next page's year (OC8), game news' League and Publisher headings sort nothing (FD5), editing an announcement drops its seconds (FF7),
and after a reload with a full screen modal open, the first Back does nothing (OE8, FE4).

Disproved: a manual score of 0 that can't be removed (OB11), nulls in the game chart (FD7), the watchlist's lost refresh (FA2), and
a blank site that lasts until cookies are cleared (part of FE2).

## Fixed

Each in its own commit.

| IDs | What was wrong |
|---|---|
| OA1, OD1 | Back did nothing after a link within the page (standings, FAQ, Discord Bot) |
| OE8 | Forward, after a step back in a full screen modal, closed the modal |
| OA2, OE9 | One failed refresh left a league's or conference's error up after later ones worked |
| FA4, FE8, OE10 | A slow answer for one league could land on the next |
| OD8, FD4, OD9, FD3 | Confirming a publisher's moves could show that publisher on the next one's page, or be refused after a cancel (also in production) |
| OF2, FF1 | The Admin Console said an action had worked when its request never reached the server, and its switches stayed moved |
| FF4 | Enter in the Admin Console's merge form merged the games |
| OF5 | Refresh on Site Announcements lost the answer to a post under way |
| OF7, FE6 | The admin pages needed `Set.prototype.intersection`, which browsers before 2024 may lack |
| OD2, FD1 | Master Games' page count ignored Filter On, so matches couldn't be reached |
| OD4 | A game with a cover but no GG token showed a broken image (22 in the snapshot) |
| OD6, OD7, FD5 | Game Changes' date, Top Bids and Drops' game and a manually scored game's score sorted by something else or nothing (also in production) |
| OF6, FE3, OD5, FF5, OE6 | Old URLs typed all in lower case reached Not Found |
| FA1 | A double click on OK sent a cancelled bid, drop or auction twice, and showed an error for it |
| OA4, OE2 | Changing a trade while it was being proposed let it be proposed twice |
| OA5, OC6 | A logged out visitor couldn't close a manager's message |
| OA6 | The manager was asked to schedule a draft in a finished year |
| OB6 | A draft's name left blank while creating a league was saved blank |
| FC3 | A player could be dragged while their league was being locked, and the move looked saved |
| OC1, FC1 | A Royale sale refused because the refund had changed couldn't be tried again without a reload |
| OE7 | A confirmation stayed open over the next page after Back |
| FD6 | Home's email warning linked to a part of the FAQ that doesn't exist |
| FB1, OB1, OB7 | Edit League after Start New Year, above |

Before the review: what `npm audit` could fix, My Other Watchlists' menu roles, the OpenCritic warning that could stick open, an unused
table rule, and Support Tickets' empty table, which a keyboard couldn't scroll on a phone.

## Tests

On the finished branch, 2026-12-07:

- **Build:** no warnings. The web image builds on Linux.
- **Unit tests:** all pass: 2,543 in .NET, run before the review's fixes (which are all in the client), and 180 in Vitest. So do the type-check and lint.
- **UI tests:** all 218 pass. New: accessibility scans of the League, Conference and admin pages, Back from a link within the page, old
  URLs in lower case, and a new year's special slots. The last three fail on the build from before their fixes.
- **Integration tests:** 360 pass. The 14 that fail are the ones that fail every December, when the counter pick deadline has passed.
- **Screenshot compare** against `06d645550`, the commit before 10e: covers 10e and families 11, 12 and 13, whose closing runs were left.
  Every changed page was looked over at 1600 and 375, and the modals at 375. axe is clean on all 306 scans.
- **bootstrap-vue-next 1.4** rewrote what shows and hides every modal, popover and alert, so it was compared with 1.2.3 on its own: 451 of 459
  captures the same, and the rest drawing noise or where the mouse rested.

Not tried: anything on a real phone. The League sheet's swipes, full screen modals' slides, and dragging in Assign Players are worth a minute each.
