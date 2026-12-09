<template>
  <responsiveModal
    id="manager-draft-game-form"
    ref="modal"
    v-slot="{ isFullScreen }"
    size="lg"
    title="Select Draft Game"
    no-footer
    :on-back="chosenGame || enteringUnlistedGame ? backToGames : null"
    @show="initialize">
    <div v-show="!chosenGame && !enteringUnlistedGame">
      <p>
        This form will allow you to draft a game for another player. You can use this if you are running a draft off of one computer, for example. If you are just looking to draft your own games, you
        should use "Draft Game" under "Player Actions".
      </p>
      <p v-if="publisher">
        Select the next game for publisher:
        <strong>{{ publisher.publisherName }} (Display Name: {{ publisher.playerName }})</strong>
      </p>
      <leagueGameSearch ref="gameSearch" :publisher-id="publisher?.publisherID" @select="chooseGame">
        <template #after-results="{ searchedName, anyFound }">
          <div class="button-row mt-3">
            <span v-if="anyFound">Don't see the game you are looking for?</span>
            <b-button id="manager-draft-select-unlisted" variant="secondary" @click="chooseUnlistedGame(searchedName)">Select unlisted game</b-button>
          </div>
        </template>
      </leagueGameSearch>
    </div>

    <section v-if="publisher && (chosenGame || enteringUnlistedGame)" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="selected-game">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToGames">Go Back</b-button>
      <masterGameSummary v-if="chosenGame" :master-game="chosenGame"></masterGameSummary>

      <form :class="{ 'mt-3': chosenGame }" @submit.prevent="draftGame">
        <div v-if="enteringUnlistedGame" class="mb-3">
          <label for="draftUnlistedGame" class="form-label">Custom Game Name</label>
          <input
            id="draftUnlistedGame"
            ref="unlistedName"
            v-model="unlistedGameName"
            type="text"
            maxlength="150"
            class="form-control"
            aria-describedby="draftUnlistedGame-hint"
            :disabled="claim.submit.isBusy"
            @input="claim.reset()" />
          <div id="draftUnlistedGame-hint" class="mt-2">
            <p class="mb-1">Enter the full name of the game you want.</p>
            <p class="mb-0">You as league manager can link this custom game with a "master game" later.</p>
          </div>
        </div>
        <p class="text-center">
          Select the next game for publisher:
          <strong>{{ publisher.publisherName }} (Display Name: {{ publisher.playerName }})</strong>
        </p>
        <managerClaimSubmit :claim="claim" button-text="Add Game to Publisher" :disabled="!gameName" ineligible-slot-question="Do you want to draft this game anyway?"></managerClaimSubmit>
      </form>
    </section>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type ManagerDraftGameRequest, type MasterGameYearViewModel, type PublisherViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import LeagueGameSearch from '@/components/league/leagueGameSearch.vue';
import ManagerClaimSubmit from '@/components/league/managerClaimSubmit.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import { useManagerClaim } from '@/composables/useManagerClaim';

interface ManagerDraftGameFormData {
  // Who was next when the modal opened. If they pick for themselves while it's open, the server refuses this one, rather
  // than give it to whoever is next then.
  publisher: PublisherViewModel | null;
  // One or the other once there's a game to draft, on the form's second step.
  chosenGame: MasterGameYearViewModel | null;
  enteringUnlistedGame: boolean;
  unlistedGameName: string;
}

export default defineComponent({
  setup() {
    return { claim: useManagerClaim() };
  },
  components: {
    LeagueGameSearch,
    ManagerClaimSubmit,
    MasterGameSummary,
    ResponsiveModal
  },
  data(): ManagerDraftGameFormData {
    return {
      publisher: null,
      chosenGame: null,
      enteringUnlistedGame: false,
      unlistedGameName: ''
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['nextPublisherUp']),
    gameName(): string {
      return this.chosenGame?.gameName ?? this.unlistedGameName.trim();
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    async initialize(): Promise<void> {
      this.publisher = this.nextPublisherUp;
      this.chosenGame = null;
      this.enteringUnlistedGame = false;
      this.claim.reset();
      if (!this.publisher) {
        return;
      }

      // The search gets the publisher when this renders.
      await this.$nextTick();
      await this.getGameSearch().start();
    },
    async chooseGame(game: MasterGameYearViewModel): Promise<void> {
      await this.getModal().slideForward(() => {
        this.claim.reset();
        this.chosenGame = game;
      });
      (this.$refs.selectedGame as HTMLElement | undefined)?.focus();
    },
    async chooseUnlistedGame(searchedName: string): Promise<void> {
      await this.getModal().slideForward(() => {
        this.claim.reset();
        this.unlistedGameName = searchedName;
        this.enteringUnlistedGame = true;
      });
      (this.$refs.unlistedName as HTMLInputElement | undefined)?.focus();
    },
    async backToGames(): Promise<void> {
      const game = this.chosenGame;
      await this.getModal().slideBack(() => {
        this.chosenGame = null;
        this.enteringUnlistedGame = false;
      });

      if (game) {
        this.getGameSearch().focusGame(game.masterGameID);
      } else {
        document.getElementById('manager-draft-select-unlisted')?.focus();
      }
    },
    getGameSearch(): InstanceType<typeof LeagueGameSearch> {
      return this.$refs.gameSearch as InstanceType<typeof LeagueGameSearch>;
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async draftGame(): Promise<void> {
      const publisher = this.publisher;
      if (!publisher || !this.gameName || !this.claim.canSend) {
        return;
      }

      const request: ManagerDraftGameRequest = {
        publisherID: publisher.publisherID,
        gameName: this.gameName,
        counterPick: false,
        masterGameID: this.chosenGame?.masterGameID,
        managerOverride: this.claim.managerOverride,
        allowIneligibleSlot: this.claim.allowIneligibleSlot
      };

      const drafted = await this.claim.send(() => leagueManagerClient.managerDraftGame(request), 'Failed to draft game.');
      if (!drafted) {
        return;
      }

      this.getModal().hide();
      await this.notifyAction(`${request.gameName} drafted by ${publisher.publisherName}`);
    }
  }
});
</script>

<style scoped>
.selected-game:focus {
  outline: none;
}
</style>
