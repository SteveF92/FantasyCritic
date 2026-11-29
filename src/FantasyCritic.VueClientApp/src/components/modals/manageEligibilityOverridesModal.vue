<template>
  <b-modal id="manage-eligibility-overrides-modal" size="lg" title="Manage Eligibility Overrides" no-footer @show="initialize">
    <b-alert v-if="search.errorInfo" variant="danger" :model-value="true">{{ search.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="alert alert-info">This option will allow you to manually allow or ban a specific game in your league, no matter what your other settings are.</div>
    <div v-if="requiredLeagueYear.settings.hasSpecialSlots" class="alert alert-warning">
      Warning! Because your league uses 'special roster slots', you should consider using the 'tag override' option, instead of this option. If you set a game as 'eligible' here, it will be eligible
      in
      <em>any</em>
      slot in your league.
    </div>
    <div v-if="requiredLeagueYear.eligibilityOverrides.length > 0">
      <table class="table table-bordered table-striped">
        <thead>
          <tr class="bg-primary">
            <th scope="col" class="game-column">Game</th>
            <th scope="col">Eligible?</th>
            <th scope="col">Reset?</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="eligibilityOverride in requiredLeagueYear.eligibilityOverrides" :key="eligibilityOverride.masterGame.masterGameID">
            <td>{{ eligibilityOverride.masterGame.gameName }}</td>
            <td>{{ formatYesNo(eligibilityOverride.eligible) }}</td>
            <td class="select-cell">
              <b-button variant="danger" :disabled="submit.isBusy" @click="resetEligibility(eligibilityOverride)">Reset</b-button>
            </td>
          </tr>
        </tbody>
      </table>
      <hr />
    </div>
    <form method="post" class="form-horizontal" role="form" @submit.prevent="searchGame">
      <div class="form-group">
        <label for="searchGameName" class="control-label">Game Name</label>
        <div class="input-group game-search-input">
          <input id="searchGameName" v-model="searchGameName" name="searchGameName" type="text" class="form-control input" />
          <span class="input-group-btn">
            <b-button variant="info" :disabled="!searchGameName || search.isBusy" @click="searchGame">Search Game</b-button>
          </span>
        </div>
        <possibleMasterGamesTable v-if="!overrideMasterGame && possibleMasterGames.length > 0" v-model="overrideMasterGame" :possible-games="possibleMasterGames"></possibleMasterGamesTable>
      </div>
    </form>
    <label v-if="overrideMasterGame" class="control-label">Selected Game: {{ overrideMasterGame.gameName }}</label>
    <div v-if="overrideMasterGame" class="eligibility-set-buttons">
      <b-button variant="danger" size="sm" :disabled="submit.isBusy" @click="setEligibility(overrideMasterGame, false)">Ban Game</b-button>
      <b-button variant="success" size="sm" :disabled="submit.isBusy" @click="setEligibility(overrideMasterGame, true)">Allow Game</b-button>
    </div>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import {
  leagueClient,
  leagueManagerClient,
  type EligibilityOverrideRequest,
  type EligibilityOverrideViewModel,
  type MasterGameYearViewModel,
  type PossibleMasterGameYearViewModel
} from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { formatYesNo } from '@/utilities/formatters';
import PossibleMasterGamesTable from '@/components/possibleMasterGamesTable.vue';
import { useRequest } from '@/composables/useRequest';

interface ManageEligibilityOverridesModalData {
  searchGameName: string;
  overrideMasterGame: MasterGameYearViewModel | null;
  possibleMasterGames: PossibleMasterGameYearViewModel[];
}

export default defineComponent({
  setup() {
    return { search: useRequest(), submit: useRequest() };
  },
  components: {
    PossibleMasterGamesTable
  },
  data(): ManageEligibilityOverridesModalData {
    return {
      searchGameName: '',
      overrideMasterGame: null,
      possibleMasterGames: []
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear'])
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    formatYesNo,
    initialize(): void {
      this.searchGameName = '';
      this.overrideMasterGame = null;
      this.possibleMasterGames = [];
      this.search.reset();
      this.submit.reset();
    },
    async searchGame(): Promise<void> {
      this.overrideMasterGame = null;
      this.possibleMasterGames = [];

      const result = await this.search.makeRequest(
        () => leagueClient.possibleMasterGames(this.searchGameName, this.requiredLeagueYear.year, this.requiredLeagueYear.league.leagueID),
        'Something went wrong when searching.'
      );
      if (!result.ok) {
        return;
      }

      this.possibleMasterGames = result.value;
    },
    async resetEligibility(eligibilityOverride: EligibilityOverrideViewModel): Promise<void> {
      const request: EligibilityOverrideRequest = {
        leagueID: this.requiredLeagueYear.league.leagueID,
        year: this.requiredLeagueYear.year,
        masterGameID: eligibilityOverride.masterGame.masterGameID
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.setGameEligibilityOverride(request), 'Something went wrong when resetting the eligibility.');
      if (result.ok) {
        await this.notifyAction(`${eligibilityOverride.masterGame.gameName}'s eligibility was reset to normal.`);
      }
    },
    async setEligibility(masterGame: MasterGameYearViewModel, eligible: boolean): Promise<void> {
      const request: EligibilityOverrideRequest = {
        leagueID: this.requiredLeagueYear.league.leagueID,
        year: this.requiredLeagueYear.year,
        masterGameID: masterGame.masterGameID,
        eligible: eligible
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.setGameEligibilityOverride(request), 'Something went wrong when setting the eligibility.');
      if (result.ok) {
        this.initialize();
        await this.notifyAction(`${masterGame.gameName} was marked as ${eligible ? 'eligible' : 'ineligible'}.`);
      }
    }
  }
});
</script>

<style scoped>
.select-cell {
  text-align: center;
}
.game-search-input {
  margin-bottom: 15px;
}

.eligibility-set-buttons {
  display: flex;
  justify-content: space-around;
}
</style>
