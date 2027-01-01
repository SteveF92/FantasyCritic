# Left over from the slot editor review

Found 2027-01-01, in the review of everything since `1886db613` before the slot editor's release. Steve left these until
after the deploy. Found by reading the code, not tried in a league.

## Bugs

### The manual score form can throw an error after saving

While the league reloads after a save, the publisher and game selects are usable again. If the manager chooses another
publisher in that moment, no game is chosen, so the form can't find the one to select again and throws "Could not find
game after update." The score is already saved.

Where: `updateChoiceAfterSubmit` in `components/league/modals/manuallyScoreGameForm.vue`.

### The create and renew pages allow a later draft that the server refuses

On the Draft step, a later draft can be given counter pick slots and no game slots. The page accepts it, but creating the
league fails with "games to draft must be at least 1". Manage Drafts allows the same draft.

Where: `CheckNewLeagueYear` in Web's `LeagueYearSettingsRequest.cs`. The rules that Manage Drafts and Edit League share are
in `DraftFunctions.ValidateDrafts`, and the client's are in `utilities/leagueSettingsValidation.ts`.

### A long settings change never reaches Discord

Discord refuses a message over 2,000 characters. A settings change is posted as one message with a line for each change,
so a long one is lost, with only a warning in the log. Slot descriptions can be 300 characters, which makes that likelier
than it was. The change itself is saved and is in the league's history.

Where: `SendLeagueActionMessage(LeagueManagerAction)` in `DiscordPushService.cs`.

### Values too big for the database give a 500

Nothing is saved, but the error doesn't say what was wrong.

- **Manual scores and bonus points of 1,000 or more.** A manager can hit this one: the form has no limit, so typing 8500
  for 85 gives only "Something went wrong when setting the manual score." The bulk score update has no limit either, but
  the client doesn't use it.
- **Games or counter picks to draft over 127, slot names over 50 characters and short names over 6.** The client limits
  these, so only a direct API call gets there.

Where: `ManualPublisherGameScoreRequest`, `BulkManualCriticScoreUpdateRequest`, `DraftSettingsRequest` and
`LeagueSlotRequest` in Web, and `LeagueOptions.Validate` in Lib.

## Questions of how it should work

### Should slots with only dates, a draft or a name count as special?

A slot is special when it has custom scores, release dates or tags. Opening and closing dates, waiting for a draft, a
name and a color don't count. A league whose slots have only those gets no Move Games button and no slot badges, so a
player can't choose which of their games is in the slot that closes early, say.

Where: `LeagueSlot.IsSpecial` and `LimitsWhenItCanBeFilled`, and `hasSpecialSlots` in the client.

### Can a slot be filled once its last release date has passed?

On and after a slot's "Must be Released Before or on Date", no unreleased game can be eligible in it. The check for
whether a draft can start counts such a slot as closed. Everywhere else it still counts as open:

- A draft waits for a player who has only that slot open, rather than skipping them.
- A bid can count on the slot when it's made, then fail when it's processed.

Where: `LeagueSlot.IsTooLateToFill` and `LeagueYear.SlotCanBeFilled`.

### Which day does game search go by?

When it says whether a game is eligible in an open slot, game search uses the slots that can be filled today. A bid uses
the day that bids are processed. So around a slot's opening or closing date, the search and the bid can disagree.

Where: `GetOpenAndFillableStandardGameSlots` in `GameSearchingService.cs`, and `GetProcessingTimeForBid` in
`GameAcquisitionService.cs`.

### Can a draft with slots tied to it be deleted?

Manage Drafts says that it can't, and disables the button. The server deletes it and leaves the slots open to any draft.
Only a page that was open before the slots were tied, or a direct API call, gets there.
`DraftTiedSlotTests.ATieIsSavedAndKeptByALaterEdit_AndGoesWithItsDraft` expects what the server does now.

Where: `DraftService.DeleteDraft`, and `hasTiedSlots` in `pages/manage-drafts.vue`.

### Who does Snake leave with the last counter pick?

With an even number of counter pick rounds in Snake, the last counter pick goes to the last publisher in the draft order.
The FAQ and the draft settings say that it goes to whoever made the last pick of standard games. That's the same person
only when the standard games are in Linear or have an odd number of rounds. With an even number of rounds in Snake, the
first publisher makes the last standard pick.

Where: "What order are counter picks chosen in?" in `pages/faq.vue`, and the recommendation of Linear in
`components/leagueSettings/draftFields.vue`.
