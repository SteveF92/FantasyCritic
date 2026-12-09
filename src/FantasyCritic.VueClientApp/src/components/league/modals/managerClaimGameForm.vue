<template>
  <responsiveModal
    id="manager-claim-game-form"
    ref="modal"
    v-slot="{ isFullScreen }"
    size="lg"
    title="Add Publisher Game"
    no-footer
    :on-back="chosenGame || enteringUnlistedGame ? backToGames : null"
    @show="initialize">
    <div v-show="!chosenGame && !enteringUnlistedGame">
      <div class="alert alert-warning">Warning! This feature is intended to fix mistakes and other exceptional circumstances. In general, managers should not be adding games to player's rosters.</div>

      <masterGameNameSearch ref="gameSearch" @select="chooseGame">
        <template #after-results="{ searchedName, anyFound }">
          <div class="button-row mt-3">
            <span v-if="anyFound">Don't see the game you are looking for?</span>
            <b-button id="claim-select-unlisted" variant="secondary" @click="chooseUnlistedGame(searchedName)">Select unlisted game</b-button>
          </div>
        </template>
      </masterGameNameSearch>
    </div>

    <section v-if="chosenGame || enteringUnlistedGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="selected-game">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToGames">Go Back</b-button>
      <masterGameSummary v-if="chosenGame" :master-game="chosenGame"></masterGameSummary>

      <form :class="{ 'mt-3': chosenGame }" @submit.prevent="addGame">
        <div v-if="enteringUnlistedGame" class="mb-3">
          <label for="claimUnlistedGame" class="form-label">Custom Game Name</label>
          <input
            id="claimUnlistedGame"
            ref="unlistedName"
            v-model="unlistedGameName"
            type="text"
            maxlength="150"
            class="form-control"
            aria-describedby="claimUnlistedGame-hint"
            :disabled="claim.submit.isBusy"
            @input="claim.reset()" />
          <div id="claimUnlistedGame-hint" class="mt-2">
            <p class="mb-1">Enter the full name of the game you want.</p>
            <p class="mb-0">You as league manager can link this custom game with a "master game" later.</p>
          </div>
        </div>
        <div class="mb-3">
          <label for="claimPublisher" class="form-label">Publisher</label>
          <b-form-select id="claimPublisher" v-model="publisherID" :disabled="claim.submit.isBusy" @update:model-value="claim.reset()">
            <option v-for="publisher in requiredLeagueYear.publishers" :key="publisher.publisherID" :value="publisher.publisherID">
              {{ publisher.publisherName }}
            </option>
          </b-form-select>
        </div>
        <b-form-checkbox v-model="counterPick" class="mb-3" :disabled="claim.submit.isBusy" @update:model-value="claim.reset()">Counter Pick</b-form-checkbox>

        <managerClaimSubmit :claim="claim" button-text="Add Game to Publisher" :disabled="!isFilledIn" ineligible-slot-question="Do you want to add this game anyway?"></managerClaimSubmit>
      </form>
    </section>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type ClaimGameRequest, type MasterGameYearViewModel, type PublisherViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import ManagerClaimSubmit from '@/components/league/managerClaimSubmit.vue';
import MasterGameNameSearch from '@/components/league/masterGameNameSearch.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import { useManagerClaim } from '@/composables/useManagerClaim';

interface ManagerClaimGameFormData {
  // One or the other once there's a game to add, on the form's second step.
  chosenGame: MasterGameYearViewModel | null;
  enteringUnlistedGame: boolean;
  unlistedGameName: string;
  // These stay when another game is chosen.
  publisherID: string | null;
  counterPick: boolean;
}

export default defineComponent({
  setup() {
    return { claim: useManagerClaim() };
  },
  components: {
    ManagerClaimSubmit,
    MasterGameNameSearch,
    MasterGameSummary,
    ResponsiveModal
  },
  data(): ManagerClaimGameFormData {
    return {
      chosenGame: null,
      enteringUnlistedGame: false,
      unlistedGameName: '',
      publisherID: null,
      counterPick: false
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear']),
    publisher(): PublisherViewModel | null {
      return this.requiredLeagueYear.publishers.find((x) => x.publisherID === this.publisherID) ?? null;
    },
    gameName(): string {
      return this.chosenGame?.gameName ?? this.unlistedGameName.trim();
    },
    isFilledIn(): boolean {
      return this.gameName.length > 0 && !!this.publisher;
    }
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    initialize(): void {
      this.chosenGame = null;
      this.enteringUnlistedGame = false;
      this.publisherID = null;
      this.counterPick = false;
      this.claim.reset();
      this.getGameSearch().start();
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
        document.getElementById('claim-select-unlisted')?.focus();
      }
    },
    getGameSearch(): InstanceType<typeof MasterGameNameSearch> {
      return this.$refs.gameSearch as InstanceType<typeof MasterGameNameSearch>;
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async addGame(): Promise<void> {
      const publisher = this.publisher;
      if (!publisher || !this.isFilledIn || !this.claim.canSend) {
        return;
      }

      const request: ClaimGameRequest = {
        publisherID: publisher.publisherID,
        gameName: this.gameName,
        counterPick: this.counterPick,
        masterGameID: this.chosenGame?.masterGameID,
        managerOverride: this.claim.managerOverride,
        allowIneligibleSlot: this.claim.allowIneligibleSlot
      };

      const added = await this.claim.send(() => leagueManagerClient.managerClaimGame(request), 'Something went wrong when adding the game.');
      if (!added) {
        return;
      }

      this.getModal().hide();
      await this.notifyAction(`${request.gameName} added to ${publisher.publisherName}`);
    }
  }
});
</script>

<style scoped>
.selected-game:focus {
  outline: none;
}
</style>
