<template>
  <b-modal id="manage-tag-overrides-modal" size="lg" title="Manage Tag Overrides" no-footer @show="initialize">
    <b-alert v-if="search.errorInfo" variant="danger" :model-value="true">{{ search.errorInfo }}</b-alert>
    <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
    <div class="alert alert-info">This option will allow you to override the tags of a game to whatever you want, if you disagree with how the site has classified something.</div>
    <div v-if="requiredLeagueYear.tagOverrides.length > 0">
      <table class="table table-bordered table-striped">
        <thead>
          <tr class="bg-primary">
            <th scope="col" class="game-column">Game</th>
            <th scope="col">Tags</th>
            <th scope="col">Reset?</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="tagOverride in requiredLeagueYear.tagOverrides" :key="tagOverride.masterGame.masterGameID">
            <td>{{ tagOverride.masterGame.gameName }}</td>
            <td>
              <span v-for="tag in tagOverride.tags" :key="tag">
                <masterGameTagBadge :tag-name="tag"></masterGameTagBadge>
              </span>
            </td>
            <td class="select-cell">
              <b-button variant="danger" :disabled="submit.isBusy" @click="resetTags(tagOverride)">Reset</b-button>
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
    <div v-if="overrideMasterGame">
      <masterGameTagSelector v-model="chosenTags"></masterGameTagSelector>
      <b-button variant="info" class="set-tags-button" size="sm" :disabled="submit.isBusy" @click="setTags(overrideMasterGame)">Set Tags</b-button>
    </div>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapActions, mapState } from 'pinia';

import {
  leagueClient,
  leagueManagerClient,
  type MasterGameTagViewModel,
  type MasterGameYearViewModel,
  type PossibleMasterGameYearViewModel,
  type TagOverrideRequest,
  type TagOverrideViewModel
} from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import MasterGameTagBadge from '@/components/masterGameTagBadge.vue';
import MasterGameTagSelector from '@/components/masterGameTagSelector.vue';
import PossibleMasterGamesTable from '@/components/possibleMasterGamesTable.vue';
import { useRequest } from '@/composables/useRequest';

interface ManageTagOverridesModalData {
  searchGameName: string;
  overrideMasterGame: MasterGameYearViewModel | null;
  possibleMasterGames: PossibleMasterGameYearViewModel[];
  chosenTags: MasterGameTagViewModel[];
}

export default defineComponent({
  setup() {
    return { search: useRequest(), submit: useRequest() };
  },
  components: {
    PossibleMasterGamesTable,
    MasterGameTagBadge,
    MasterGameTagSelector
  },
  data(): ManageTagOverridesModalData {
    return {
      searchGameName: '',
      overrideMasterGame: null,
      possibleMasterGames: [],
      chosenTags: []
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear'])
  },
  methods: {
    ...mapActions(useLeagueStore, ['notifyAction']),
    initialize(): void {
      this.searchGameName = '';
      this.overrideMasterGame = null;
      this.possibleMasterGames = [];
      this.chosenTags = [];
      this.search.reset();
      this.submit.reset();
    },
    async resetTags(tagOverride: TagOverrideViewModel): Promise<void> {
      const request: TagOverrideRequest = {
        leagueID: this.requiredLeagueYear.league.leagueID,
        year: this.requiredLeagueYear.year,
        masterGameID: tagOverride.masterGame.masterGameID,
        tags: []
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.setGameTagOverride(request), 'Something went wrong when resetting the tags.');
      if (result.ok) {
        await this.notifyAction(`${tagOverride.masterGame.gameName} had its tags reset.`);
      }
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
    async setTags(masterGame: MasterGameYearViewModel): Promise<void> {
      const request: TagOverrideRequest = {
        leagueID: this.requiredLeagueYear.league.leagueID,
        year: this.requiredLeagueYear.year,
        masterGameID: masterGame.masterGameID,
        tags: this.chosenTags.map((x) => x.name)
      };

      const result = await this.submit.makeRequest(() => leagueManagerClient.setGameTagOverride(request), 'Something went wrong when setting the tags.');
      if (result.ok) {
        this.initialize();
        await this.notifyAction(`${masterGame.gameName} had its tags overridden.`);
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
.set-tags-button {
  margin-top: 10px;
  width: 100%;
}
</style>
