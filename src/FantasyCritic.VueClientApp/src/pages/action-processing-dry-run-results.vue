<template>
  <header class="page-header">
    <h1>Action Processing Dry Run Results</h1>
  </header>

  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>
  <template v-else-if="dryRunResults">
    <section class="mb-4">
      <h2>Drops</h2>
      <b-button v-b-toggle.drop-collapse variant="primary">Toggle Collapse <span class="visually-hidden">Drops</span></b-button>
      <b-collapse id="drop-collapse" class="mt-2">
        <div v-if="dryRunResults.dropActions.length === 0" class="alert alert-info">No games dropped.</div>
        <b-table v-else :items="dryRunResults.dropActions" :fields="gameFields" primary-key="masterGameID" :tbody-tr-class="gameRowClass" bordered striped small responsive>
          <template #cell(gameName)="data">
            <masterGamePopover :master-game="data.item"></masterGamePopover>
          </template>
          <template #cell(maximumReleaseDate)="data">
            {{ formatMasterGameReleaseDate(data.item, false) }}
          </template>
          <template #cell(tags)="data">
            <masterGameTagBadge v-for="tag in data.item.tags" :key="tag" :tag-name="tag" short></masterGameTagBadge>
          </template>
        </b-table>
      </b-collapse>
    </section>

    <section class="mb-4">
      <h2>Bids</h2>
      <b-button v-b-toggle.bid-collapse variant="primary">Toggle Collapse <span class="visually-hidden">Bids</span></b-button>
      <b-collapse id="bid-collapse" class="mt-2">
        <div v-if="dryRunResults.pickupActions.length === 0" class="alert alert-info">No games picked up.</div>
        <b-table v-else :items="dryRunResults.pickupActions" :fields="gameFields" primary-key="masterGameID" :tbody-tr-class="gameRowClass" bordered striped small responsive>
          <template #cell(gameName)="data">
            <masterGamePopover :master-game="data.item"></masterGamePopover>
          </template>
          <template #cell(maximumReleaseDate)="data">
            {{ formatMasterGameReleaseDate(data.item, false) }}
          </template>
          <template #cell(tags)="data">
            <masterGameTagBadge v-for="tag in data.item.tags" :key="tag" :tag-name="tag" short></masterGameTagBadge>
          </template>
        </b-table>
      </b-collapse>
    </section>

    <section class="mb-4">
      <h2>Actions</h2>
      <b-button v-b-toggle.action-collapse variant="primary">Toggle Collapse <span class="visually-hidden">Actions</span></b-button>
      <b-collapse id="action-collapse" class="mt-2">
        <b-table v-model:sort-by="sortBy" :items="dryRunResults.leagueActions" :fields="actionFields" bordered striped responsive>
          <template #cell(timestamp)="data">
            {{ formatDateTime(data.item.timestamp) }}
          </template>
          <template #cell(managerAction)="data">
            {{ formatYesNo(data.item.managerAction) }}
          </template>
        </b-table>
      </b-collapse>
    </section>

    <section class="mb-4">
      <h2>League Action Sets</h2>
      <b-button v-b-toggle.league-action-sets-collapse variant="primary">Toggle Collapse <span class="visually-hidden">League Action Sets</span></b-button>
      <b-collapse id="league-action-sets-collapse" class="mt-2">
        <leagueActionSet
          v-for="leagueActionSet in dryRunResults.leagueActionSets"
          :key="`${leagueActionSet.leagueID}-${leagueActionSet.processSetID}`"
          :league-action-set="leagueActionSet"
          mode="dryRunPage"></leagueActionSet>
      </b-collapse>
    </section>
  </template>

  <loadingSpinner v-else />
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import type { BTableSortBy, TableField, TableRowType, TableStrictClassValue } from 'bootstrap-vue-next';

import { actionRunnerClient, type ActionedGameSetViewModel, type LeagueActionViewModel, type MasterGameViewModel } from '@/api/clients';
import { formatMasterGameReleaseDate } from '@/globalFunctions';
import { formatDateTime, formatYesNo } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import LeagueActionSet from '@/components/league/leagueActionSet.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'actionProcessingDryRunResults',
  meta: {
    title: 'Action Processing Dry Run Results',
    adminOnly: true
  }
});

interface ActionProcessingDryRunResultsData {
  dryRunResults: ActionedGameSetViewModel | null;
  sortBy: BTableSortBy[];
}

export default defineComponent({
  setup() {
    const gameFields: TableField<MasterGameViewModel>[] = [
      { key: 'gameName', label: 'Name', sortable: true, thClass: 'bg-primary' },
      { key: 'maximumReleaseDate', label: 'Release Date', sortable: true, thClass: 'bg-primary' },
      { key: 'tags', label: 'Tags', thClass: 'bg-primary' }
    ];
    const actionFields: TableField<LeagueActionViewModel>[] = [
      { key: 'leagueName', label: 'League Name', sortable: true, thClass: 'bg-primary' },
      { key: 'publisherName', label: 'Publisher Name', sortable: true, thClass: 'bg-primary' },
      { key: 'timestamp', label: 'Timestamp', sortable: true, thClass: 'bg-primary' },
      { key: 'actionType', label: 'Action Type', sortable: true, thClass: 'bg-primary' },
      { key: 'description', label: 'Description', thClass: 'bg-primary' },
      { key: 'managerAction', label: 'Manager Action?', thClass: 'bg-primary' }
    ];

    return { gameFields, actionFields, load: useRequest() };
  },
  components: {
    LeagueActionSet,
    MasterGamePopover,
    MasterGameTagBadge,
    LoadingSpinner
  },
  data(): ActionProcessingDryRunResultsData {
    return {
      dryRunResults: null,
      sortBy: [{ key: 'timestamp', order: 'desc' }]
    };
  },
  async created() {
    const result = await this.load.makeRequest(() => actionRunnerClient.actionProcessingDryRun(), 'Something went wrong with the dry run.');
    if (!result.ok) {
      return;
    }

    this.dryRunResults = result.value;
  },
  methods: {
    formatDateTime,
    formatYesNo,
    formatMasterGameReleaseDate,
    //A game the dry run couldn't process is red.
    gameRowClass(item: MasterGameViewModel | null, type: TableRowType): TableStrictClassValue {
      if (!item || type !== 'row' || !item.error) {
        return '';
      }

      return 'table-danger';
    }
  }
});
</script>

<style scoped>
/* The link orange is hard to read on a failed game's red. */
section :deep(.table-danger .link-button) {
  color: inherit;
}
</style>
