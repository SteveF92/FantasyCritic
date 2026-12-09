<template>
  <responsiveModal
    id="manage-eligibility-overrides-modal"
    ref="modal"
    v-slot="{ isFullScreen }"
    size="lg"
    title="Manage Eligibility Overrides"
    no-footer
    :on-back="chosenGame ? backToOverrides : null"
    @show="initialize">
    <div v-show="!chosenGame" ref="overrides" tabindex="-1" class="step">
      <p>This option will allow you to manually allow or ban a specific game in your league, no matter what your other settings are.</p>

      <b-alert v-if="resetRequest.errorInfo" variant="danger" :model-value="true">{{ resetRequest.errorInfo }}</b-alert>
      <table v-if="requiredLeagueYear.eligibilityOverrides.length > 0" class="table table-bordered table-striped">
        <thead>
          <tr class="bg-primary">
            <th scope="col">Game</th>
            <th scope="col">Eligible?</th>
            <th scope="col">Reset?</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="eligibilityOverride in requiredLeagueYear.eligibilityOverrides" :key="eligibilityOverride.masterGame.masterGameID">
            <td>
              <masterGamePopover :master-game="eligibilityOverride.masterGame"></masterGamePopover>
            </td>
            <td>{{ formatYesNo(eligibilityOverride.eligible) }}</td>
            <td>
              <b-button variant="danger" size="sm" class="position-relative" :disabled="resetRequest.isBusy" @click="resetEligibility(eligibilityOverride)">
                Reset
                <span class="visually-hidden">{{ eligibilityOverride.masterGame.gameName }}</span>
              </b-button>
            </td>
          </tr>
        </tbody>
      </table>

      <masterGameNameSearch ref="gameSearch" @select="chooseGame"></masterGameNameSearch>
    </div>

    <section v-if="chosenGame" ref="selectedGame" tabindex="-1" aria-label="Selected Game" class="step">
      <b-button v-if="!isFullScreen" variant="secondary" class="mb-3" @click="backToOverrides">Go Back</b-button>
      <masterGameSummary :master-game="chosenGame"></masterGameSummary>

      <div v-if="requiredLeagueYear.settings.hasSpecialSlots" class="alert alert-warning mt-3 mb-0">
        Warning! Because your league uses 'special roster slots', you should consider using the 'tag override' option, instead of this option. If you set a game as 'eligible' here, it will be eligible
        in
        <em>any</em>
        slot in your league.
      </div>
      <div class="button-row mt-3">
        <b-button variant="danger" class="flex-fill" :disabled="submit.isBusy" @click="setEligibility(false)">Ban Game</b-button>
        <b-button variant="success" class="flex-fill" :disabled="submit.isBusy" @click="setEligibility(true)">Allow Game</b-button>
      </div>
      <div ref="errors">
        <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true" class="mt-3">{{ submit.errorInfo }}</b-alert>
      </div>
    </section>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import { leagueManagerClient, type EligibilityOverrideRequest, type EligibilityOverrideViewModel, type MasterGameYearViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { formatYesNo } from '@/utilities/formatters';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';
import MasterGameNameSearch from '@/components/league/masterGameNameSearch.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import MasterGameSummary from '@/components/shared/masterGameSummary.vue';
import { useRequest } from '@/composables/useRequest';

interface ManageEligibilityOverridesModalData {
  chosenGame: MasterGameYearViewModel | null;
}

export default defineComponent({
  setup() {
    return { submit: useRequest(), resetRequest: useRequest() };
  },
  components: {
    MasterGameNameSearch,
    MasterGamePopover,
    MasterGameSummary,
    ResponsiveModal
  },
  data(): ManageEligibilityOverridesModalData {
    return {
      chosenGame: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear'])
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    formatYesNo,
    initialize(): void {
      this.chosenGame = null;
      this.submit.reset();
      this.resetRequest.reset();
      this.getGameSearch().start();
    },
    async chooseGame(game: MasterGameYearViewModel): Promise<void> {
      await this.getModal().slideForward(() => {
        this.submit.reset();
        this.resetRequest.reset();
        this.chosenGame = game;
      });
      (this.$refs.selectedGame as HTMLElement | undefined)?.focus();
    },
    async backToOverrides(): Promise<void> {
      const game = this.chosenGame;
      if (!game) {
        return;
      }

      await this.getModal().slideBack(() => {
        this.chosenGame = null;
      });
      this.getGameSearch().focusGame(game.masterGameID);
    },
    getGameSearch(): InstanceType<typeof MasterGameNameSearch> {
      return this.$refs.gameSearch as InstanceType<typeof MasterGameNameSearch>;
    },
    getModal(): InstanceType<typeof ResponsiveModal> {
      return this.$refs.modal as InstanceType<typeof ResponsiveModal>;
    },
    async resetEligibility(eligibilityOverride: EligibilityOverrideViewModel): Promise<void> {
      const request: EligibilityOverrideRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        masterGameID: eligibilityOverride.masterGame.masterGameID
      };

      const result = await this.resetRequest.makeRequest(() => leagueManagerClient.setGameEligibilityOverride(request), 'Something went wrong when resetting the eligibility.');
      if (result.ok) {
        await this.notifyAction(`${eligibilityOverride.masterGame.gameName}'s eligibility was reset to normal.`);
      }
    },
    async setEligibility(eligible: boolean): Promise<void> {
      const game = this.chosenGame;
      if (!game) {
        return;
      }

      const request: EligibilityOverrideRequest = {
        leagueID: this.requiredLeagueYear.leagueID,
        year: this.requiredLeagueYear.year,
        masterGameID: game.masterGameID,
        eligible: eligible
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.setGameEligibilityOverride(request), 'Something went wrong when setting the eligibility.');
      if (!result.ok) {
        // On a phone, the buttons are near the bottom of the screen and the error would be below them.
        await this.$nextTick();
        (this.$refs.errors as HTMLElement | undefined)?.scrollIntoView({ block: 'nearest' });
        return;
      }

      // Back to the overrides, where the new one will be.
      await this.getModal().slideBack(this.initialize);
      const overrides = this.$refs.overrides as HTMLElement | undefined;
      overrides?.focus();
      overrides?.scrollIntoView();
      await this.notifyAction(`${game.gameName} was marked as ${eligible ? 'eligible' : 'ineligible'}.`);
    }
  }
});
</script>

<style scoped>
.step:focus {
  outline: none;
}
</style>
