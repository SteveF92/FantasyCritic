<template>
  <b-card tag="section">
    <b-card-title tag="h2">Royale Groups</b-card-title>

    <b-tabs pills class="royale-groups-tabs">
      <b-tab v-if="isAuth" title="My Groups" title-item-class="tab-header">
        <b-list-group v-if="myGroups && myGroups.length > 0" tag="ul" role="list" class="group-list mb-3">
          <b-list-group-item v-for="group in myGroups" :key="group.groupID" tag="li">
            <router-link :to="groupQuarterLink(group.groupID)" class="group-link">{{ group.groupName }}</router-link>
            <div class="group-detail text-white">{{ formatMemberCount(group.memberCount) }}</div>
          </b-list-group-item>
        </b-list-group>
        <div v-else-if="myGroups" class="text-body-secondary small">No groups yet.</div>
        <b-button v-b-modal="'createRoyaleGroupModal'" variant="primary" size="sm" class="mb-2">Create Group</b-button>
      </b-tab>

      <b-tab title="Featured" title-item-class="tab-header">
        <b-list-group v-if="rulesBasedGroups && rulesBasedGroups.length > 0" tag="ul" role="list" class="group-list mb-3">
          <b-list-group-item v-for="group in rulesBasedGroups" :key="group.groupID" tag="li">
            <router-link :to="groupQuarterLink(group.groupID)" class="group-link">{{ group.groupName }}</router-link>
            <div class="group-detail text-white">{{ formatMemberCount(group.memberCount) }}</div>
          </b-list-group-item>
        </b-list-group>
        <div v-else-if="rulesBasedGroups" class="text-body-secondary small">No featured groups.</div>
      </b-tab>

      <b-tab title="Search" title-item-class="tab-header">
        <form class="mb-2" @submit.prevent="emitSearchRequest">
          <b-input-group>
            <b-form-input :model-value="groupSearchQuery" placeholder="Search groups by name..." aria-label="Search groups by name" @update:model-value="onSearchInput"></b-form-input>
            <b-button type="submit" variant="primary" :disabled="!canSearch">Search</b-button>
          </b-input-group>
        </form>

        <b-list-group v-if="groupSearchResults && groupSearchResults.length > 0" tag="ul" role="list" class="group-list mb-3">
          <b-list-group-item v-for="group in groupSearchResults" :key="group.groupID" tag="li">
            <router-link :to="groupQuarterLink(group.groupID)" class="group-link">{{ group.groupName }}</router-link>
            <div class="group-detail text-white">{{ formatMemberCount(group.memberCount) }} &middot; {{ formatPascalCaseToTitleKebabCase(group.groupType) }}</div>
          </b-list-group-item>
        </b-list-group>
        <div v-if="groupSearchQuery && groupSearchQuery.trim().length >= 2 && groupSearchResults && groupSearchResults.length === 0" class="text-body-secondary small">No groups found.</div>
      </b-tab>
    </b-tabs>
  </b-card>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';
import type { RouteLocationRaw } from 'vue-router';

import type { RoyaleGroupViewModel } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { formatMemberCount, formatPascalCaseToTitleKebabCase } from '@/utilities/formatters';

export default defineComponent({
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
    formatPascalCaseToTitleKebabCase,
    formatMemberCount,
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

.group-list {
  --bs-list-group-item-padding-x: 0.5rem;
  --bs-list-group-item-padding-y: 0.25rem;
  max-height: 420px;
  overflow-y: auto;
}

div :deep(.tab-header) {
  margin-bottom: 5px;
}
</style>
