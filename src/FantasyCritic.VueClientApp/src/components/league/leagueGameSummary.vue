<template>
  <div class="container-fluid">
    <span class="full-toggle-section">
      <span v-if="requiredLeagueYear.settings.hasSpecialSlots" class="single-toggle-section">
        <label for="viewModeToggle" class="form-label">View Mode</label>
        <toggleSwitch id="viewModeToggle" v-model="editableDraftOrderView" class="toggle" :labels="{ checked: 'Draft Order', unchecked: 'Slot Order' }" :width="107" />
      </span>

      <span class="single-toggle-section">
        <label for="showProjectionsToggle" class="form-label">Show Projections</label>
        <toggleSwitch id="showProjectionsToggle" v-model="editableShowProjections" class="toggle" :labels="{ checked: 'On', unchecked: 'Off' }" />
      </span>
    </span>
    <div class="row league-summary">
      <div v-for="publisher in publishers" :key="publisher.publisherID" class="col-xl-6 col-lg-12">
        <a :id="publisher.publisherID" />
        <minimalPlayerGameTable :publisher="publisher" :league-year="requiredLeagueYear"></minimalPlayerGameTable>
      </div>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import { useLeagueStore } from '@/store/leagueStore';
import ToggleSwitch from '@/components/generic/toggleSwitch.vue';
import MinimalPlayerGameTable from '@/components/league/gameTables/minimalPlayerGameTable.vue';

export default defineComponent({
  components: {
    MinimalPlayerGameTable,
    ToggleSwitch
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear', 'showProjections', 'draftOrderView', 'publishers']),
    editableShowProjections: {
      get(): boolean {
        return this.showProjections;
      },
      set(value: boolean): void {
        const leagueStore = useLeagueStore();
        leagueStore.setShowProjections(value);
      }
    },
    editableDraftOrderView: {
      get(): boolean {
        return this.draftOrderView;
      },
      set(value: boolean): void {
        const leagueStore = useLeagueStore();
        leagueStore.setDraftOrderView(value);
      }
    }
  }
});
</script>

<style scoped>
.full-toggle-section {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
}

.single-toggle-section {
  display: flex;
  gap: 3px;
}
</style>
