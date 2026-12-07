<template>
  <div>
    <gameSearchBox v-model="searchGameName" :busy="search.isBusy" @search="searchGame" />
    <b-alert v-if="search.errorInfo" variant="danger" :model-value="true">{{ search.errorInfo }}</b-alert>
    <loadingSpinner v-if="search.isBusy" />
    <template v-if="possibleMasterGames">
      <possibleMasterGamesTable v-if="possibleMasterGames.length > 0" ref="gamesTable" :possible-games="possibleMasterGames" @update:model-value="$emit('select', $event)"></possibleMasterGamesTable>
      <b-alert v-else variant="info" :model-value="true">No games were found.</b-alert>
      <slot name="after-results" :searched-name="searchGameName.trim()" :any-found="possibleMasterGames.length > 0"></slot>
    </template>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { leagueClient, type MasterGameYearViewModel, type PossibleMasterGameYearViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import PossibleMasterGamesTable from '@/components/league/possibleMasterGamesTable.vue';
import GameSearchBox from '@/components/shared/gameSearchBox.vue';
import { useRequest } from '@/composables/useRequest';

interface MasterGameNameSearchData {
  searchGameName: string;
  // Null until there's been a search.
  possibleMasterGames: PossibleMasterGameYearViewModel[] | null;
}

// Finds a game by its name, for the manager's forms. leagueGameSearch also lists the top available games, but for a
// publisher, and a manager may not have one.
export default defineComponent({
  setup() {
    return { search: useRequest() };
  },
  components: {
    GameSearchBox,
    LoadingSpinner,
    PossibleMasterGamesTable
  },
  emits: {
    select: (_game: MasterGameYearViewModel) => true
  },
  data(): MasterGameNameSearchData {
    return {
      searchGameName: '',
      possibleMasterGames: null
    };
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear'])
  },
  methods: {
    // Starts over, with a name in the box if there's one to suggest.
    start(gameName: string = ''): void {
      this.searchGameName = gameName;
      this.possibleMasterGames = null;
      this.search.reset();
    },
    focusGame(masterGameID: string): void {
      (this.$refs.gamesTable as InstanceType<typeof PossibleMasterGamesTable> | undefined)?.focusGame(masterGameID);
    },
    async searchGame(): Promise<void> {
      this.possibleMasterGames = null;

      const result = await this.search.makeRequest(
        () => leagueClient.possibleMasterGames(this.searchGameName, this.requiredLeagueYear.year, this.requiredLeagueYear.leagueID),
        'Something went wrong when searching.'
      );
      if (!result.ok) {
        return;
      }

      this.possibleMasterGames = result.value;
    }
  }
});
</script>
