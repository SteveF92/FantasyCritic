<template>
  <div class="league-actions bg-secondary">
    <div v-if="userPublisher">
      <div class="publisher-section">
        <div v-if="userPublisher.publisherIcon && iconIsValid" class="publisher-icon">
          {{ userPublisher.publisherIcon }}
        </div>
        <div class="publisher-name-section">
          <h2 class="publisher-name">{{ userPublisher.publisherName }}</h2>
          <p class="player-name">{{ userPublisher.playerName }}</p>
        </div>
      </div>
      <hr />
    </div>
    <div>
      <h2 class="actions-heading">Public Actions</h2>
      <ul class="actions-list">
        <li>
          <router-link :to="{ name: 'leagueHistory', params: { leagueid: requiredLeague.leagueID, year: requiredLeagueYear.year } }">See League History</router-link>
        </li>
        <li><button v-b-modal="`leagueOptionsModal_${requiredLeague.leagueID}-${requiredLeagueYear.year}`" type="button" class="link-button">See League Options</button></li>
        <li><button v-b-modal="'eligibility-overrides-modal'" type="button" class="link-button">See Eligibility Overrides</button></li>
        <li><button v-b-modal="'tag-overrides-modal'" type="button" class="link-button">See Tag Overrides</button></li>
        <li v-if="requiredLeagueYear.drafts.length >= 2"><button v-b-modal="'draft-schedule-modal'" type="button" class="link-button">See Draft Schedule</button></li>
      </ul>
    </div>
    <div v-if="userPublisher">
      <h2 class="actions-heading">Player Actions</h2>
      <ul class="actions-list">
        <li>
          <strong>Publisher Details</strong>
          <ul class="actions-list">
            <li>
              <router-link :to="{ name: 'publisher', params: { publisherid: userPublisher.publisherID } }">
                <template v-if="requiredLeagueYear.settings.hasSpecialSlots && !yearIsFinished">My Publisher Details / Move Games</template>
                <template v-else>My Publisher Details</template>
              </router-link>
            </li>
            <li><button v-b-modal="'change-publisher-name-form'" type="button" class="link-button">Change Publisher Name</button></li>
            <li v-if="isPlusUser"><button v-b-modal="'change-publisher-icon-form'" type="button" class="link-button">Change Publisher Icon</button></li>
            <li v-if="isPlusUser"><button v-b-modal="'change-publisher-slogan-form'" type="button" class="link-button">Change Publisher Slogan</button></li>
          </ul>
        </li>
        <template v-if="!yearIsFinished">
          <li v-if="hasPendingOrActiveDraft">
            <strong>Draft Actions</strong>
            <ul class="actions-list">
              <li v-if="activeDraft?.draftIsActive && !activeDraft?.draftingCounterPicks && userIsNextInDraft">
                <button v-b-modal="'player-draft-game-form'" type="button" class="link-button">Draft Game</button>
              </li>
              <li v-if="activeDraft?.draftIsActive && activeDraft?.draftingCounterPicks && userIsNextInDraft">
                <button v-b-modal="'player-draft-counter-pick-form'" type="button" class="link-button">Draft Counter Pick</button>
              </li>
              <li><button v-b-modal="'edit-auto-draft-form'" type="button" class="link-button">Set Auto Draft</button></li>
            </ul>
          </li>
          <li>
            <strong>Game Actions</strong>
            <ul class="actions-list">
              <li><button v-b-modal="'gameQueueForm'" type="button" class="link-button">Watchlist</button></li>
              <li v-if="biddingAllowed"><button v-b-modal="'bid-game-form'" type="button" class="link-button">Make a Bid</button></li>
              <li v-if="biddingAllowed"><button v-b-modal="'bid-counter-pick-form'" type="button" class="link-button">Make a Counter Pick Bid</button></li>
              <li v-if="biddingAllowed"><button v-b-modal="'current-bids-form'" type="button" class="link-button">My Current Bids</button></li>
              <li v-if="tradesAllowed"><button v-b-modal="'propose-trade-form'" type="button" class="link-button">Propose a Trade</button></li>
              <li v-if="tradesAllowed"><button v-b-modal="'active-trades-modal'" type="button" class="link-button">Active Trades</button></li>
              <li v-if="dropsAllowed"><button v-b-modal="'drop-game-form'" type="button" class="link-button">Drop a Game</button></li>
              <li v-if="dropsAllowed && userPublisher.superDropsAvailable > 0">
                <button v-b-modal="'super-drop-game-form'" type="button" class="link-button">Use a Super Drop</button>
              </li>
              <li v-if="dropsAllowed"><button v-b-modal="'current-drops-form'" type="button" class="link-button">My Pending Drops</button></li>
            </ul>
          </li>
        </template>
      </ul>
    </div>

    <div v-if="requiredLeague.isManager">
      <div v-if="activeDraft?.draftIsActive || activeDraft?.draftIsPaused">
        <h2 class="actions-heading">Draft Management</h2>
        <ul class="actions-list">
          <li v-if="activeDraft?.draftIsActive">
            <button v-if="activeDraft?.draftingCounterPicks" v-b-modal="'manager-draft-counter-pick-form'" type="button" class="link-button">Draft Game for Next Player</button>
            <button v-else v-b-modal="'manager-draft-game-form'" type="button" class="link-button">Draft Game for Next Player</button>
          </li>
          <li>
            <button v-b-modal="'set-pause-modal'" type="button" class="link-button">
              <template v-if="activeDraft?.draftIsPaused">Resume Draft</template>
              <template v-else>Pause Draft</template>
            </button>
          </li>
          <li><button v-b-modal="'reset-draft-modal'" type="button" class="link-button">Reset Draft</button></li>
          <li v-if="activeDraft?.draftIsPaused"><button v-b-modal="'undo-last-draft-action-modal'" type="button" class="link-button">Undo Last Drafted Game</button></li>
          <li v-else>
            Undo Last Drafted Game
            <span class="action-note">(Pause Draft First)</span>
          </li>
          <li v-if="activeDraft?.draftIsPaused"><button v-b-modal="'skip-current-draft-pick-modal'" type="button" class="link-button">Skip Current Pick</button></li>
          <li v-else>
            Skip Current Pick
            <span class="action-note">(Pause Draft First)</span>
          </li>
        </ul>
      </div>
      <h2 class="actions-heading">Manage League</h2>
      <ul class="actions-list">
        <li>
          <strong>League Management</strong>
          <ul class="actions-list">
            <li><button v-b-modal="'manager-message-modal'" type="button" class="link-button">Post new Message to League</button></li>
            <li><button v-b-modal="'change-league-options-form'" type="button" class="link-button">Change General League Options</button></li>
            <li v-if="!yearIsFinished">
              <router-link :to="{ name: 'editLeague', params: { leagueid: requiredLeague.leagueID, year: requiredLeagueYear.year } }">Change Year-Specific Options</router-link>
            </li>
            <li v-if="!yearIsFinished">
              <router-link :to="{ name: 'manageDrafts', params: { leagueid: requiredLeague.leagueID, year: requiredLeagueYear.year } }">Manage Drafts</router-link>
            </li>
            <li v-if="readyToSetDraftOrder"><button v-b-modal="'edit-draft-order-form'" type="button" class="link-button">Edit Draft Order</button></li>
            <li v-if="postDraftPlayable"><button v-b-modal="'special-auctions-modal'" type="button" class="link-button">Special Auctions</button></li>
            <li><button v-b-modal="'transfer-manager-modal'" type="button" class="link-button">Promote new League Manager</button></li>
            <li v-if="firstDraftFinished && yearIsFinished">
              <button v-b-modal="'under-review-modal'" type="button" class="link-button">
                {{ requiredLeagueYear.underReview ? 'Disable Editing Finished Year' : 'Enable Editing Finished Year' }}
              </button>
            </li>
            <li><button v-b-modal="'add-new-league-year-form'" type="button" class="link-button">Start New Year</button></li>
          </ul>
        </li>
        <li>
          <strong>Player Management</strong>
          <ul class="actions-list">
            <li><button v-b-modal="'invite-player-form'" type="button" class="link-button">Invite a Player</button></li>
            <li v-if="!playStarted"><button v-b-modal="'manage-active-players-form'" type="button" class="link-button">Manage Active Players</button></li>
            <li v-if="!playStarted"><button v-b-modal="'create-publisher-for-user-form'" type="button" class="link-button">Create Publisher For User</button></li>
            <li v-if="hasPendingOrActiveDraft"><button v-b-modal="'manager-set-auto-draft-form'" type="button" class="link-button">Edit Player Auto Draft</button></li>
            <li v-if="!yearIsFinished"><button v-b-modal="'manager-edit-publishers-form'" type="button" class="link-button">Edit Publishers</button></li>
            <li v-if="postDraftEditable"><button v-b-modal="'manager-claim-game-form'" type="button" class="link-button">Add Publisher Game</button></li>
            <li v-if="postDraftEditable"><button v-b-modal="'remove-game-form'" type="button" class="link-button">Remove Publisher Game</button></li>
            <li v-if="!yearIsFinished && !draftIsActiveOrPaused"><button v-b-modal="'reassign-publisher-modal'" type="button" class="link-button">Reassign a Publisher</button></li>
            <li v-if="!yearIsFinished && !draftIsActiveOrPaused"><button v-b-modal="'disconnect-player-modal'" type="button" class="link-button">Disconnect a Player</button></li>
            <li v-if="!yearIsFinished && !draftIsActiveOrPaused && hasPublisherWithNoPlayer">
              <button v-b-modal="'remove-publisher-modal'" type="button" class="link-button">Remove a Publisher</button>
            </li>
            <li><button v-b-modal="'remove-player-modal'" type="button" class="link-button">Remove a Player From the League</button></li>
          </ul>
        </li>
        <li v-if="!yearIsFinished || postDraftEditable">
          <strong>Override Actions</strong>
          <ul class="actions-list">
            <li v-if="postDraftEditable"><button v-b-modal="'manager-associate-game-form'" type="button" class="link-button">Associate Unlinked Game</button></li>
            <li v-if="postDraftEditable"><button v-b-modal="'manually-score-game-form'" type="button" class="link-button">Score a Game Manually</button></li>
            <li v-if="!yearIsFinished"><button v-b-modal="'manually-set-will-not-release-form'" type="button" class="link-button">Override "Will not Release"</button></li>
            <li v-if="!yearIsFinished"><button v-b-modal="'manage-eligibility-overrides-modal'" type="button" class="link-button">Override Game Eligibility</button></li>
            <li v-if="!yearIsFinished"><button v-b-modal="'manage-tag-overrides-modal'" type="button" class="link-button">Override Game Tags</button></li>
          </ul>
        </li>
      </ul>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { publisherIconIsValid } from '@/globalFunctions';
import { useAuthStore } from '@/store/authStore';
import { useLeagueStore } from '@/store/leagueStore';

export default defineComponent({
  computed: {
    ...mapState(useAuthStore, ['isPlusUser']),
    ...mapState(useLeagueStore, [
      'requiredLeague',
      'requiredLeagueYear',
      'userPublisher',
      'publishers',
      'activeDraft',
      'userIsNextInDraft',
      'playStarted',
      'readyToSetDraftOrder',
      'firstDraftFinished',
      'hasPendingOrActiveDraft',
      'draftIsActiveOrPaused',
      'biddingAllowed',
      'tradesAllowed',
      'dropsAllowed',
      'yearIsFinished',
      'postDraftPlayable',
      'postDraftEditable'
    ]),
    iconIsValid(): boolean {
      return publisherIconIsValid(this.userPublisher?.publisherIcon);
    },
    hasPublisherWithNoPlayer(): boolean {
      return (this.publishers ?? []).some((x) => !x.userID);
    }
  }
});
</script>

<style scoped>
.league-actions {
  border: 2px solid var(--bs-primary);
  padding-left: 5px;
  padding-right: 5px;
}

.publisher-name {
  word-break: break-word;
}

.publisher-section {
  text-align: center;
  margin-top: 5px;
  padding: 5px;
}

.publisher-icon {
  font-size: 75px;
  padding: 5px;
}

/* An h4's look and an h5's, which these were. */
.actions-heading {
  font-size: calc(1.275rem + 0.3vw);
}

@media (min-width: 1200px) {
  .actions-heading {
    font-size: 1.5rem;
  }
}

.player-name {
  margin-bottom: 0.5rem;
  font-size: 1.25rem;
  font-weight: bold;
  line-height: 1.2;
}

.publisher-name-section {
  margin-top: 10px;
  margin-left: 10px;
}

.actions-list {
  list-style: square;
  padding-left: 20px;
}

.action-note {
  display: block;
  padding-left: 15px;
}
</style>
