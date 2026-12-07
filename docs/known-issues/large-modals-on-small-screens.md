# Large modals on small screens

Raised 2026-12-05 at the start of 10c of the client refresh's page pass. Started 2026-12-06 with Royale's Purchase
Game. The League page's modals are decided case by case in 10d and 10e (Steve), and Conference's in family 11. The page
pass plan's "Large modals on small screens" bullet, under "To settle with the first family that meets them", has the
ideas for what each kind of modal could become.

## The problem

On a phone, an `lg` or `xl` modal is a full-width box over a page that scrolls. A modal with a game search or a
results table is long, so its header (and its footer, with the OK button) scrolls away while you work through the
results.

`size="lg"` only applies from `lg` (992px) up. Below that, every `lg` and `xl` modal was Bootstrap's 500px box. Fixed
from 768 to 991px (see below); from 576 to 767px one that isn't full screen still is.

## Settled so far

- **`fullscreen="md"`** (2026-12-06, Steve). BModal's `fullscreen` takes a breakpoint and adds Bootstrap's
  `modal-fullscreen-md-down`. Below 768px the dialog fills the screen and `.modal-body` scrolls under a fixed
  header and footer. Upright phones are full screen. Tablets and most phones on their side (an iPhone 16 is 852px) get a box. The site's
  modals are already square with no header or footer border, so the only visible change is the size.
- **It's set on each modal**, next to its `size`, not in `BApp`'s defaults: a short confirmation, or a modal
  opened over another, stays a box.
- **The page behind holds still** (2026-12-06). Dragging on a modal's header or empty space scrolled the page under it.
  `html` had `overflow-y: scroll`, which kept the `overflow: hidden` that bootstrap-vue-next puts on the body from
  reaching the page. It has `scrollbar-gutter: stable` instead, for every modal and the League page's phone sheet.
- **720px boxes from 768 to 991px** (Steve, 2026-12-06), for every `lg` and `xl` modal, in `_modal.scss`.
- **Back closes a full screen modal** (Steve, 2026-12-06). It looks like a page, and Back used to leave the page under
  it. While one is open it has a history entry of its own, which the router never sees (`modalHistory.ts`,
  `useModalBack`). Only a modal that opened full screen: on a wider window Back still leaves the page.
- **A shared modal** (Steve, 2026-12-06): `generic/responsiveModal` is full screen below `md`, with a shorter header there
  and a back arrow on the left in place of the X. Back does what the arrow does: closes the modal or, while the modal
  passes an `on-back`, calls that to go back a step. Its slot gets `isFullScreen`, so a modal can hide a button of its own
  that the arrow replaces. League Options and Purchase Game use it; the others move to it as 10d and 10e reach them.
- **It slides** (Steve, 2026-12-06). Full screen, the modal slides in from the right and back out, and Purchase Game
  slides between its list and the chosen game by calling the modal's `slideForward` and `slideBack`. Neither runs for
  someone who asked for less motion, or when the browser says it animated the move itself (an iOS edge swipe; tried only
  by faking that flag).
- **The page slides with it** (Steve, 2026-12-06): off to the left as a full screen modal comes in, and back as it goes.
  It's CSS, in `_modal.scss`: the elements with `slides-with-modal` move, the nav, `main` and the footer. The whole app
  can't move as one, since the phone bar and the toasts would stop being fixed to the window. A layout in `main` with
  fixed parts puts the class on its own parts, as `sidebarLayout` does, and they move instead of `main`. The page doesn't
  slide for someone who asked for less motion, after an iOS edge swipe (tried only by faking its flag), or when a link in
  the modal leaves for another page. Not tried on a real phone: the League page is long, so check that it's smooth there.
- **Make a Bid** (`bidGameForm`), **Make a Counter Pick Bid** (`bidCounterPickForm`), **Pending Bids**
  (`currentBidsForm`), **Drop a Game** (`dropGameForm`) and **Super Drop a Game** (`superDropGameForm`) are done
  (2026-12-06), checked in the browser at 375 and 1280 wide. Pending Bids' table is cards on a phone (`.card-table`).
  **Pending Drops** (`currentDropsForm`) is too, though it's a small box on a large window. So is **Watchlist**
  (`gameQueueForm`), checked at 800 as well, its table cards on a phone too, and **Propose Trade**
  (`proposeTradeForm`), **Active Trades** (`activeTradesModal`), **Edit Auto Draft** (`editAutoDraftForm`),
  **Select Draft Game** (`playerDraftGameForm`), **Select Counter Pick** (`playerDraftCounterPickForm`) and **Manage
  Special Auctions** (`specialAuctionsModal`). The
  publisher forms (create, and change name, icon and slogan) are too, and so are Eligibility Overrides and Tag Overrides,
  small boxes on a large window like Pending Drops. Of the manager's, **Edit Publishers**
  (`managerEditPublishersForm`) is, and so is **Transfer Manager** (`transferManagerModal`), now a small box on a large window.
- **League Options** (`leagueOptionsModal`) is done (2026-12-06), checked in the browser at 375, 800 and 1100 wide.
- **Royale's Purchase Game** (`royalePurchaseGameForm`) was the first, in `8c6668f31`. Checked in the
  browser at 375, 800 and 1600 wide, by `RoyaleTests.PurchaseAGameOnAPhone` (at 375 the header stays in view while
  the list scrolls), and by the screenshot compare against `555bf2763`, which captures a full-screen modal whole.

## Focus after a purchase

On Purchase Game at 375 wide, one scripted purchase made within a second of opening the modal left focus on the
dialog instead of the row's Select button. A second purchase at the same width, and one at 1600, focused the Select
button. Not seen since: `PurchaseAGameOnAPhone` buys straight from the list the modal opens with and checks focus is
on the Select button, and it passed 20 times in a row.

## Tables wider than a phone

At 375, Purchase Game's results table (Name, Release Date, Cost, Action) is wider than the screen and scrolls
sideways, so its Select buttons start half off the right edge. Full screen gives it 16px more than the box did, not
enough. The League page's game modals have tables of the same kind. Make a Bid's has no Cost, so it fits at 375 unless a
page has a long unbroken word in a name or "Unannounced" for a date; then it scrolls sideways too.

## Where

Counted 2026-12-06: 15 `lg` or `xl` modals besides the sixteen above, all in `src/FantasyCritic.VueClientApp/src/components`.

| Kind | Modals |
|---|---|
| A game search or results table | `managerDraftGameForm`, `managerClaimGameForm`, `managerAssociateGameForm`, `manageEligibilityOverridesModal`, `manageTagOverridesModal` |
| Lists to read or manage | `draftScheduleModal` |
| Long forms | `managerSetAutoDraftForm`, `managerMessageModal` |
| Short forms and confirmations | `removeGameForm` |
| Conference (family 11) | `addLeagueToConference`, `addNewConferenceYear`, `assignPlayers`, `conferenceManagerMessageForm`, `invitePlayers`, `renewLeagueForNewYear` |

All but Conference's are in `league/modals/` (10d and 10e). Manager Draft is to share Make a Bid's game search.
The other families' modals are short forms and confirmations.
