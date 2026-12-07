<template>
  <header class="page-header">
    <h1>Recent Master Game Changes</h1>
  </header>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>

  <div class="button-row mb-3">
    <b-button
      :variant="mode === RecentMasterGameChangeMode.All ? 'primary' : 'secondary'"
      :aria-pressed="mode === RecentMasterGameChangeMode.All"
      :disabled="load.isBusy"
      @click="mode = RecentMasterGameChangeMode.All">
      All
    </b-button>
    <b-button
      :variant="mode === RecentMasterGameChangeMode.NewGames ? 'primary' : 'secondary'"
      :aria-pressed="mode === RecentMasterGameChangeMode.NewGames"
      :disabled="load.isBusy"
      @click="mode = RecentMasterGameChangeMode.NewGames">
      New games
    </b-button>
    <b-button
      :variant="mode === RecentMasterGameChangeMode.Changes ? 'primary' : 'secondary'"
      :aria-pressed="mode === RecentMasterGameChangeMode.Changes"
      :disabled="load.isBusy"
      @click="mode = RecentMasterGameChangeMode.Changes">
      Changes
    </b-button>
  </div>

  <b-table v-if="recentChanges && !load.isBusy && !load.errorInfo" small bordered striped responsive :items="recentChanges" :fields="gameFields">
    <template #cell(masterGame.gameName)="data">
      <masterGamePopover :master-game="data.item.masterGame"></masterGamePopover>
    </template>
    <template #cell(change.timestamp)="data">
      {{ formatDateLong(data.item.change.timestamp) }}
    </template>
    <template #cell(description)="data">
      {{ data.item.change.description }}
    </template>
  </b-table>
  <loadingSpinner v-else-if="load.isBusy" />
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { type TableField } from 'bootstrap-vue-next';

import { gameClient, RecentMasterGameChangeMode, type CompleteMasterGameChangeViewModel } from '@/api/clients';
import { formatDateLong } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'gameChanges',
  meta: {
    title: 'Game Changes',
    isPublic: true
  }
});

interface RecentMasterGameChangesData {
  mode: RecentMasterGameChangeMode;
  recentChanges: CompleteMasterGameChangeViewModel[] | null;
}

export default defineComponent({
  setup() {
    return { RecentMasterGameChangeMode, load: useRequest() };
  },
  components: {
    MasterGamePopover,
    LoadingSpinner
  },
  data(): RecentMasterGameChangesData {
    return {
      mode: RecentMasterGameChangeMode.All,
      recentChanges: null
    };
  },
  computed: {
    gameFields(): TableField<CompleteMasterGameChangeViewModel>[] {
      const fields: TableField<CompleteMasterGameChangeViewModel>[] = [
        { key: 'masterGame.gameName', label: 'Name', sortable: true, thClass: 'bg-primary' },
        {
          key: 'change.timestamp',
          label: this.mode === RecentMasterGameChangeMode.NewGames ? 'Date Added' : 'Date of Change',
          sortable: true,
          thClass: 'bg-primary'
        }
      ];
      if (this.mode !== RecentMasterGameChangeMode.NewGames) {
        fields.push({ key: 'description', label: 'Description', thClass: 'bg-primary' });
      }
      return fields;
    }
  },
  watch: {
    mode() {
      this.fetchRecentChanges();
    }
  },
  async created() {
    await this.fetchRecentChanges();
  },
  methods: {
    formatDateLong,
    async fetchRecentChanges(): Promise<void> {
      const result = await this.load.makeRequest(() => gameClient.getRecentMasterGameChanges(this.mode), 'Something went wrong when fetching recent game changes.');
      if (result.ok) {
        this.recentChanges = result.value;
      }
    }
  }
});
</script>
