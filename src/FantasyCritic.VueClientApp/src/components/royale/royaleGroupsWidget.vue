<template>
  <b-card tag="section">
    <b-card-title tag="h2">Royale Groups</b-card-title>

    <b-tabs pills class="royale-groups-tabs">
      <b-tab v-if="isAuth" title="My Groups" title-item-class="tab-header">
        <b-table v-if="myGroups && myGroups.length > 0" :items="myGroups" :fields="groupFields" thead-class="hidden_header" bordered striped responsive small class="royale-groups-table">
          <template #cell(groupName)="data">
            <router-link :to="groupQuarterLink(data.item.groupID)" class="group-link">{{ data.item.groupName }}</router-link>
            <div class="group-detail text-white">{{ memberCountText(data.item.memberCount) }}</div>
          </template>
        </b-table>
        <div v-else-if="myGroups" class="text-body-secondary small">No groups yet.</div>
        <b-button v-b-modal="'createRoyaleGroupModal'" variant="primary" size="sm" class="mb-2">Create Group</b-button>
      </b-tab>

      <b-tab title="Featured" title-item-class="tab-header">
        <b-table
          v-if="rulesBasedGroups && rulesBasedGroups.length > 0"
          :items="rulesBasedGroups"
          :fields="groupFields"
          thead-class="hidden_header"
          bordered
          striped
          responsive
          small
          class="royale-groups-table">
          <template #cell(groupName)="data">
            <router-link :to="groupQuarterLink(data.item.groupID)" class="group-link">{{ data.item.groupName }}</router-link>
            <div class="group-detail text-body-secondary">{{ memberCountText(data.item.memberCount) }}</div>
          </template>
        </b-table>
        <div v-else-if="rulesBasedGroups" class="text-body-secondary small">No featured groups.</div>
      </b-tab>

      <b-tab title="Search" title-item-class="tab-header">
        <form class="mb-2" @submit.prevent="emitSearchRequest">
          <b-input-group>
            <b-form-input :model-value="groupSearchQuery" placeholder="Search groups by name..." aria-label="Search groups by name" @update:model-value="onSearchInput"></b-form-input>
            <b-button type="submit" variant="primary" :disabled="!canSearch">Search</b-button>
          </b-input-group>
        </form>

        <b-table
          v-if="groupSearchResults && groupSearchResults.length > 0"
          :items="groupSearchResults"
          :fields="groupFields"
          thead-class="hidden_header"
          bordered
          striped
          responsive
          small
          class="royale-groups-table">
          <template #cell(groupName)="data">
            <router-link :to="groupQuarterLink(data.item.groupID)" class="group-link">{{ data.item.groupName }}</router-link>
            <div class="group-detail text-body-secondary">{{ memberCountText(data.item.memberCount) }} &middot; {{ data.item.groupType }}</div>
          </template>
        </b-table>
        <div v-if="groupSearchQuery && groupSearchQuery.trim().length >= 2 && groupSearchResults && groupSearchResults.length === 0" class="text-body-secondary small">No groups found.</div>
      </b-tab>
    </b-tabs>
  </b-card>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';
import type { RouteLocationRaw } from 'vue-router';
import type { TableField } from 'bootstrap-vue-next';

import type { RoyaleGroupViewModel } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';

export default defineComponent({
  setup() {
    const groupFields: TableField<RoyaleGroupViewModel>[] = [{ key: 'groupName', label: '' }];

    return { groupFields };
  },
  props: {
    myGroups: { type: Array as PropType<RoyaleGroupViewModel[] | null>, default: null },
    rulesBasedGroups: { type: Array as PropType<RoyaleGroupViewModel[] | null>, default: null },
    year: { type: Number, required: true },
    quarter: { type: Number, required: true },
    groupSearchQuery: { type: String, default: '' },
    groupSearchResults: { type: Array as PropType<RoyaleGroupViewModel[] | null>, default: null }
  },
  emits: {
    'search-query-change': (_value: string) => true,
    'search-request': () => true
  },
  computed: {
    ...mapState(useAuthStore, ['isAuth']),
    canSearch(): boolean {
      return this.groupSearchQuery.trim().length >= 2;
    }
  },
  methods: {
    memberCountText(memberCount: number): string {
      return memberCount === 1 ? '1 member' : `${memberCount} members`;
    },
    groupQuarterLink(groupID: string): RouteLocationRaw {
      return { name: 'royaleGroupQuarter', params: { groupid: groupID, year: this.year, quarter: this.quarter } };
    },
    onSearchInput(value: string | number | null): void {
      this.$emit('search-query-change', String(value ?? ''));
    },
    emitSearchRequest(): void {
      this.$emit('search-request');
    }
  }
});
</script>

<style scoped>
.card {
  background: rgba(50, 50, 50, 0.8);
}

.card-title {
  font-size: 25px;
}

.group-link {
  font-weight: bold;
}

.group-detail {
  font-size: 13px;
  margin-top: 2px;
}

.royale-groups-table {
  max-height: 420px;
}

div :deep(.hidden_header) {
  display: none;
}

div :deep(.tab-header) {
  margin-bottom: 5px;
}
</style>
