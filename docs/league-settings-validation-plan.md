# League settings validation

Part of family 7 of the page pass ([client-refresh-page-pass-plan.md](client-refresh-page-pass-plan.md)): checklist
item 10, "one statement of the rules", for Create League, Create Conference, Edit League and Manage Drafts.

Done (2026-12-05).

## The problem

The settings are checked in three places that disagree, and between them some invalid settings reach the server.

- **The fields' rules** (vee-validate `ValidationField`s in `leagueYearSettings`, `DraftCreationSettings`,
  `leagueCreationPresets` and the pages) show an error under the box, but never disable the button.
- **Each page's `leagueYearIsValid`** is all that disables the button. It repeats the standard games range, holds
  counter picks to 20, and checks the name, the player count, the number of drafts and the bids-before-next-draft
  dates. Create League, Create Conference and Edit League each have their own copy.
- **The server** checks ranges with `[Range]` and the rest in each request's `IsValid()`.

What that lets through, or blocks for no reason:

| Setting | Field | Page | Server |
|---|---|---|---|
| Counter picks | up to 50, no minimum | 0 to 20 | 0 to 50 |
| Minimum bid | 0 to 100 | not checked | not checked: anything is saved |
| Drop limits | 0 to 100 | not checked | 0 to 100 |
| Games to draft, counter picks to draft | 1 to 50, 0 to 50 | Edit League's first draft only | at least 1, at least 0 |
| Counter picks to draft, "must be from this draft" | not checked | not checked | no more than games to draft |
| Special slots without a tag | a warning | not checked | refused |
| Games to draft over the total | a warning | not checked | refused |

## Decisions

- **Counter picks: 0 to 50, and no more than the standard games** (Steve, 2026-12-05), on the field and the
  server.
- **Minimum bid: 0 to 100 on the server** (Steve), as the field already says.
- **Fields own their limits.** Each page's `<form>` becomes a `ValidationForm`. A `ValidationField` registers with
  the nearest form even from inside a child component, so its `meta.valid` covers every field in the settings
  components. The number checks leave `leagueYearIsValid`.
- **The page keeps only what spans fields**, in one shared helper with Vitest tests in place of three copies: at
  least two drafts in Multi Draft, the bids-before-next-draft dates, every special slot having a tag, no more
  special slots than standard games, and games to draft within the total. It returns the problems as messages, so
  the page can say what's wrong in place of "Some of your settings are invalid".
- **A rule that depends on another value stays a field rule**, with the other value in its rules: counter picks'
  maximum follows the standard games, counter picks to draft's follows games to draft when "must be from this
  draft" is on.
- **The button is disabled unless both pass.** The two warnings the server refuses (slots without a tag, too many
  games to draft) block it too, in place of letting the request fail after Create.
- **Manage Drafts** has no vee-validate. Its add and edit forms are separate requests, so each gets its own
  `ValidationForm`.

## Steps

One commit each, reviewed before the next.

1. **Server** (done). `[Range(0, 100)]` on `LeagueYearSettingsRequest.MinimumBidAmount`. More counter picks than
   standard games is refused in the domain, `LeagueOptions.Validate()`, which creating a league or conference and
   editing a year already call; `DraftService.CreateDraft` now validates the options a new draft changes, since
   its additional counter picks can raise the total too. `LeagueSettingsValidationTests` covers Create League,
   Edit League and a new draft, and that as many counter picks as standard games is allowed. The API clients don't
   change. An existing league with more counter picks than standard games can't be saved from Edit League or get
   a new draft with slots until it has fewer; check production for any before deploying.
2. **The shared helper and the field rules** (done). `utilities/leagueSettingsValidation.ts`: `leagueSettingsProblems`
   lists the cross-field problems in the server's words, and `counterPicksLimit` and `counterPicksToDraftLimit` give
   the two limits that follow another value. Counter picks are `min_value:0` up to the lower of 50 and the standard
   games; counter picks to draft at most games to draft while "must be from this draft" is on, which every draft
   is by default, Standard ones included. Vitest covers the helper, and a mounted `ValidationForm` whose limit
   changes: `meta.valid` follows it with the field untouched, and the field's error shows and clears. The pages
   don't use the helper yet.
3. **Create League** (done). The page calls `useValidationForm()` (vee-validate's `useForm`, exported beside
   `ValidationForm`) in `setup()`, not the `ValidationForm` component: the button, the warning and the "ever valid"
   watcher all need the form's validity outside the template's slot, and the settings components' fields register
   with it all the same. Create League is enabled when there's a name, `meta.valid`, and no problem from the helper;
   the warning lists the helper's problems, or says "Some of your settings are invalid" for a field's error, which
   shows under its field. The draft dates warning beside the drafts comes from the helper's `draftDatesProblem`.
   UI tests: counter picks over the standard games, a minimum bid of 200 and a special slot without a tag each
   disable Create League with a message, and fixing it enables it.
4. **Create Conference** (done). The same as Create League; `ConferenceTests.InvalidSettingsBlockCreatingAConference`
   covers counter picks over the standard games and a special slot without a tag. Its page pass comes after, and
   will look at its warnings saying "Can't create league" on a conference page.
5. **Edit League** (done). The same. The helper gets the first draft while there's one, from `DraftCreationSettings`
   in the slot, and the league's drafts once there are two, as the server checks the standard games against them.
   The list sits under its existing "Some of your settings are invalid." `LeagueSettingsTests.InvalidSettingsBlockConfirmingThem`
   covers counter picks over the standard games and games to draft over them.
6. **Manage Drafts** (done). A `ValidationForm` component for each of its two forms, not `useValidationForm`, since
   one page-wide form would let an error in one block the other's button. Both check the name, games to draft (0 to
   50) and counter picks to draft (`counterPicksToDraftLimit`); adding also checks the additional standard games
   (at least 0) and additional counter picks, up to the room the new standard games leave
   (`additionalCounterPicksLimit`). The helper's `emptyDraftProblem` refuses a draft of no games and no counter
   picks, and `untaggedSpecialSlotProblem` a new special slot without a tag: the server accepts that from Manage
   Drafts but refuses it from Edit League, so it would leave the league's settings unsaveable. The add form resets
   its validation after a draft is added. UI test: `LeagueSettingsTests.ManageDraftsBlocksAnInvalidNewDraft`.

## Found along the way

Logged in the page pass's [Found along the way](client-refresh-page-pass-plan.md#found-along-the-way) as family 7.
