<template>
  <b-table :items="conferences" :fields="conferenceFields" thead-class="hidden_header" bordered striped>
    <template #cell(conferenceName)="data">
      <div class="row-flex">
        <router-link :to="{ name: 'conference', params: { conferenceid: data.item.conferenceID, year: data.item.activeYear } }" class="conference-icon" tabindex="-1" aria-hidden="true">
          <font-awesome-icon icon="globe" size="2x" />
        </router-link>
        <div>
          <router-link :to="{ name: 'conference', params: { conferenceid: data.item.conferenceID, year: data.item.activeYear } }" class="conference-link">{{ data.item.conferenceName }}</router-link>
          <div class="manager">Manager: {{ data.item.conferenceManagerDisplayName }}</div>
          <div v-if="data.item.royaleGroupID && activeRoyaleQuarter" class="manager">
            <router-link :to="{ name: 'royaleGroupQuarter', params: { groupid: data.item.royaleGroupID, year: activeRoyaleQuarter.year, quarter: activeRoyaleQuarter.quarter } }">
              View Royale Group
            </router-link>
          </div>
        </div>
      </div>
    </template>
  </b-table>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';
import { type TableField } from 'bootstrap-vue-next';

import { type MinimalConferenceViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';

export default defineComponent({
  setup() {
    const conferenceFields: TableField<MinimalConferenceViewModel>[] = [{ key: 'conferenceName' }];
    return { conferenceFields };
  },
  props: {
    conferences: { type: Array as PropType<MinimalConferenceViewModel[]>, required: true }
  },
  computed: {
    ...mapState(useInterLeagueStore, ['activeRoyaleQuarter'])
  }
});
</script>

<style scoped>
table :deep(.hidden_header) {
  display: none;
}

.row-flex {
  display: flex;
}

.conference-icon {
  margin-top: 5px;
  margin-right: 17px;
  width: 40px;
  font-size: 20px;
}

.conference-link {
  font-weight: bold;
  margin-bottom: 0;
  padding-bottom: 0;
}

.manager {
  margin-top: 0;
  padding-top: 0;
  font-size: 14px;
}
</style>
