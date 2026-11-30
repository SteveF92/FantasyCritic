<template>
  <h1>Recent Master Game Changes</h1>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>

  <div class="mb-3">
    <b-button class="me-2" :variant="mode === RecentMasterGameChangeMode.All ? 'primary' : 'secondary'" :disabled="load.isBusy" @click="mode = RecentMasterGameChangeMode.All">All</b-button>
    <b-button class="me-2" :variant="mode === RecentMasterGameChangeMode.NewGames ? 'primary' : 'secondary'" :disabled="load.isBusy" @click="mode = RecentMasterGameChangeMode.NewGames">
      New games
    </b-button>
    <b-button :variant="mode === RecentMasterGameChangeMode.Changes ? 'primary' : 'secondary'" :disabled="load.isBusy" @click="mode = RecentMasterGameChangeMode.Changes">Changes</b-button>
  </div>

  <div v-if="recentChanges && !load.isBusy && !load.errorInfo">
    <b-table small bordered striped responsive :items="recentChanges" :fields="gameFields">
      <template #cell(masterGame.gameName)="data">
        <masterGamePopover :master-game="data.item.masterGame"></masterGamePopover>
      </template>
      <template #cell(timestamp)="data">
        {{ formatDateLong(data.item.change.timestamp) }}
      </template>
      <template #cell(description)="data">
        {{ data.item.change.description }}
      </template>
      <template #cell(changedByUser)="data">
        {{ data.item.change.changedByUser.displayName }}
      </template>
    </b-table>
  </div>

  <div v-else-if="load.isBusy" class="spinner">
    <font-awesome-icon icon="circle-notch" size="5x" spin :style="{ color: '#D6993A' }" />
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { type TableField } from 'bootstrap-vue-next';

import { gameClient, RecentMasterGameChangeMode, type CompleteMasterGameChangeViewModel } from '@/api/clients';
import { formatDateLong } from '@/utilities/formatters';
import MasterGamePopover from '@/components/masterGamePopover.vue';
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
    MasterGamePopover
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
          key: 'timestamp',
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
      const result = await this.load.makeRequest(() => gameClient.getRecentMasterGameChanges(this.mode), 'Something went wrong when loading the recent changes.');
      if (result.ok) {
        this.recentChanges = result.value;
      }
    }
  }
});
</script>

<style scoped>
.spinner {
  display: flex;
  justify-content: space-around;
}
</style>
