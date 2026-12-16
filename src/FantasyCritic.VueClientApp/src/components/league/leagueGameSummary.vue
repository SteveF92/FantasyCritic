<template>
  <div>
    <div class="full-toggle-section">
      <div v-if="requiredLeagueYear.settings.hasSpecialSlots" class="single-toggle-section">
        <label for="viewModeToggle" class="form-label">View Mode</label>
        <toggleSwitch id="viewModeToggle" v-model="editableDraftOrderView" :labels="{ checked: 'Draft Order', unchecked: 'Slot Order' }" :width="107" />
      </div>

      <div class="single-toggle-section">
        <label for="showProjectionsToggle" class="form-label">Show Projections</label>
        <toggleSwitch id="showProjectionsToggle" v-model="editableShowProjections" :labels="{ checked: 'On', unchecked: 'Off' }" />
      </div>
    </div>
    <div class="publishers-space">
      <div class="publishers">
        <div v-for="publisher in publishers" :id="publisher.publisherID" :key="publisher.publisherID">
          <minimalPlayerGameTable :publisher="publisher" :league-year="requiredLeagueYear" :show-projections="showProjections" :draft-order-view="draftOrderView"></minimalPlayerGameTable>
        </div>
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

/* Two to a row once there's the room two had beside the sidebar at 1200px, whatever the sidebar is doing. */
.publishers-space {
  container-type: inline-size;
}

.publishers {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  column-gap: 1.5rem;
}

@container (min-width: 700px) {
  .publishers {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

/* Three at 1080p with the sidebar collapsed, two with it open, and more on wider screens. */
@container (min-width: 1700px) {
  .publishers {
    grid-template-columns: repeat(auto-fit, minmax(550px, 1fr));
  }
}
</style>
