# API breaking changes

API shape changes that would break existing clients, held until the TypeScript conversion
([typescript-conversion-plan.md](typescript-conversion-plan.md)) is done. Each one was found during the
conversion; the client works around it until then.

## 1. Group a Royale game's owner-only fields (done)

**Where:** `RoyalePublisherGameViewModel` (`FantasyCritic.Web/Models/Responses/Royale`).

**Before:** `MasterGame`, `AmountSpent`, `RefundAmount` and `LockDateTime` were four separate nullable
properties. The server filled all four together when the game wasn't hidden or the viewer owned it, and
left all four null otherwise. Nothing in the response said which case applied: `GameHidden` is also true
for the owner's own hidden games, which still get the fields.

**Changed:** the four are in one nullable `RoyalePublisherGameDetailsViewModel? Details`, so the API says
they come together or not at all. `Locked` moved in with them. Since a18e5ec5c it was also filled only for
viewers who could see the game, and was `false` for everyone else whether or not the game was locked.

**Client:** `utilities/royaleGames.ts` still narrows a game to `OwnRoyalePublisherGame` when the owner picks
it to sell or set a budget, and checks `details` once. `royalePublisher`'s table cells check `details` for
"Hidden Until Release".

## 2. Remove `PublisherGameViewModel.Linked` (done)

**Where:** `PublisherGameViewModel` (`FantasyCritic.Web`).

**Now:** `Linked` is `[Obsolete]` since the TypeScript conversion's step 11. A game is linked when it has a
`masterGame`, and the client already reads that.

**Change:** remove the property, once no client still reads it.
