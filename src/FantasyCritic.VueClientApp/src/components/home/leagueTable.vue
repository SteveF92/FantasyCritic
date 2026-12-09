<template>
  <b-alert v-if="setArchiveStatus.errorInfo" variant="danger" :model-value="true">{{ setArchiveStatus.errorInfo }}</b-alert>
  <b-alert v-if="unfollow.errorInfo" variant="danger" :model-value="true">{{ unfollow.errorInfo }}</b-alert>
  <b-table :items="leagues" :fields="leagueFields" thead-class="hidden_header" bordered striped>
    <template #cell(leagueName)="data">
      <div class="row-flex">
        <div class="league-icon-area">
          <router-link :to="{ name: 'league', params: { leagueid: data.item.leagueID, year: data.item.activeYear } }" class="league-icon" tabindex="-1" aria-hidden="true">
            <font-awesome-icon v-if="leagueIcon !== 'user'" :icon="leagueIcon" size="2x" />
            <template v-else>
              <font-awesome-icon v-if="data.item.conferenceID" icon="globe" size="2x" />
              <font-awesome-icon v-if="!data.item.conferenceID && data.item.customRulesLeague" icon="book" size="2x" />
              <font-awesome-icon
                v-if="!data.item.conferenceID && !data.item.customRulesLeague && data.item.mostRecentYearType === 'OneShot'"
                v-b-popover.hover.top="'One Shot League'"
                icon="1"
                size="2x" />
              <font-awesome-icon
                v-if="!data.item.conferenceID && !data.item.customRulesLeague && data.item.mostRecentYearType === 'MultiDraft'"
                v-b-popover.hover.top="'Multi Draft League'"
                icon="list-ol"
                size="2x" />
              <font-awesome-icon v-if="!data.item.conferenceID && !data.item.customRulesLeague && data.item.mostRecentYearType === 'Standard'" icon="user" size="2x" />
            </template>
          </router-link>
        </div>
        <div>
          <router-link :to="{ name: 'league', params: { leagueid: data.item.leagueID, year: data.item.activeYear } }" class="league-link">
            {{ data.item.activeYearLeagueYearName || data.item.leagueName }}
          </router-link>
          <div v-if="data.item.activeYearLeagueYearName" class="league-detail">{{ data.item.leagueName }}</div>
          <div v-if="data.item.conferenceID" class="league-detail">
            Conference:
            <router-link :to="{ name: 'conference', params: { conferenceid: data.item.conferenceID, year: data.item.activeYear } }" class="conference-link">{{ data.item.conferenceName }}</router-link>
          </div>
          <div class="league-detail">
            Manager:
            <span v-if="data.item.leagueManager.userID === userInfo!.userID" class="fw-bold">
              {{ data.item.leagueManager.displayName }}
            </span>
            <span v-else>{{ data.item.leagueManager.displayName }}</span>
          </div>
          <div v-if="data.item.royaleGroupID && activeRoyaleQuarter" class="league-detail">
            <router-link :to="{ name: 'royaleGroupQuarter', params: { groupid: data.item.royaleGroupID, year: activeRoyaleQuarter.year, quarter: activeRoyaleQuarter.quarter } }">
              View Royale Group
            </router-link>
          </div>
        </div>
        <div v-if="showArchive" class="archive-button-section">
          <button type="button" class="font-awesome-button" aria-label="Archive league" :disabled="setArchiveStatus.isBusy" @click="setArchive(data.item, true)">
            <font-awesome-icon v-b-popover.hover.focus.right="'Archive this league (only affects you)'" class="archive-button" icon="archive" />
          </button>
        </div>
        <div v-if="showUnArchive" class="archive-button-section">
          <button type="button" class="font-awesome-button" aria-label="Un-archive league" :disabled="setArchiveStatus.isBusy" @click="setArchive(data.item, false)">
            <font-awesome-icon v-b-popover.hover.focus.right="'Un-Archive this league (only affects you)'" class="archive-button" icon="thumbtack" />
          </button>
        </div>
        <div v-if="showUnfollow" class="unfollow-button-section">
          <b-button size="sm" variant="secondary" :disabled="unfollow.isBusy" @click="confirmUnfollow(data.item)">Unfollow</b-button>
        </div>
      </div>
    </template>
  </b-table>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';
import type { TableField } from 'bootstrap-vue-next';

import { leagueClient, type FollowLeagueRequest, type LeagueWithStatusViewModel, type SetArchiveStatusRequest } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { useConfirm } from '@/utilities/confirm';
import { useRequest } from '@/composables/useRequest';

export default defineComponent({
  setup() {
    const leagueFields: TableField<LeagueWithStatusViewModel>[] = [{ key: 'leagueName' }];
    return { confirm: useConfirm(), leagueFields, setArchiveStatus: useRequest(), unfollow: useRequest() };
  },
  props: {
    leagues: { type: Array as PropType<LeagueWithStatusViewModel[]>, required: true },
    leagueIcon: { type: String as PropType<'user' | 'users' | 'archive' | 'atom'>, required: true },
    showArchive: { type: Boolean },
    showUnArchive: { type: Boolean },
    showUnfollow: { type: Boolean }
  },
  emits: {
    'league-unfollowed': (_value: string) => true
  },
  computed: {
    ...mapState(useAuthStore, ['userInfo']),
    ...mapState(useInterLeagueStore, ['activeRoyaleQuarter'])
  },
  methods: {
    async setArchive(league: LeagueWithStatusViewModel, shouldArchive: boolean) {
      const model: SetArchiveStatusRequest = {
        leagueID: league.leagueID,
        archive: shouldArchive
      };
      const failureMessage = shouldArchive ? 'Something went wrong when archiving that league.' : 'Something went wrong when un-archiving that league.';
      const result = await this.setArchiveStatus.makeRequest(() => leagueClient.setArchiveStatus(model), failureMessage);
      if (result.ok) {
        league.archived = shouldArchive;
      }
    },
    async confirmUnfollow(league: LeagueWithStatusViewModel) {
      const leagueName = league.activeYearLeagueYearName || league.leagueName;
      const confirmed = await this.confirm(`Are you sure you want to unfollow ${leagueName}?`, {
        title: 'Unfollow League',
        okTitle: 'Unfollow',
        okVariant: 'danger',
        cancelTitle: 'Cancel'
      });
      if (!confirmed) {
        return;
      }

      const model: FollowLeagueRequest = {
        leagueID: league.leagueID
      };
      const result = await this.unfollow.makeRequest(() => leagueClient.unfollowLeague(model), 'Something went wrong when unfollowing that league.');
      if (result.ok) {
        this.$emit('league-unfollowed', league.leagueID);
      }
    }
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

.league-icon-area {
  display: flex;
  align-items: center;
  justify-content: center;
}

.league-icon {
  width: 40px;
  font-size: 20px;
  margin-right: 21px;
  margin-left: 2px;
}

.league-link {
  font-weight: bold;
  margin-bottom: 0;
  padding-bottom: 0;
}

.league-detail {
  margin-top: 0;
  padding-top: 0;
  font-size: 14px;
}

.archive-button-section,
.unfollow-button-section {
  margin-left: auto;
  align-self: flex-end;
}

.archive-button {
  width: 35px;
  height: 35px;
  margin-bottom: 5px;
}

.archive-button:hover {
  color: grey;
}
</style>
