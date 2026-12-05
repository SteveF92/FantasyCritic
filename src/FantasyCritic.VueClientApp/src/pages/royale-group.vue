<template>
  <b-alert v-if="joined" variant="success" :model-value="true">You have joined the group!</b-alert>
  <b-alert v-if="join.errorInfo" variant="danger" :model-value="true">{{ join.errorInfo }}</b-alert>
  <b-alert v-if="submit.errorInfo" variant="danger" :model-value="true">{{ submit.errorInfo }}</b-alert>
  <b-alert v-if="load.errorInfo" variant="danger" :model-value="true">{{ load.errorInfo }}</b-alert>

  <div v-if="group">
    <div v-if="pendingInviteCode && isAuth && !isMember" class="alert alert-info">
      You've been invited to join this group!
      <b-button variant="primary" class="ms-2" :disabled="join.isBusy" @click="joinViaInviteLink">Join Group</b-button>
    </div>

    <div class="publisher-header bg-secondary">
      <h1 class="publisher-name">{{ group.groupName }}</h1>
      <dl v-if="group.managerDisplayName" class="label-value-list fs-5 mb-0">
        <div>
          <dt>Managed by:</dt>
          <dd>{{ group.managerDisplayName }}</dd>
        </div>
      </dl>
      <p class="fs-5">{{ formatMemberCount(group.memberCount) }}</p>
    </div>

    <div v-if="group.leagueID" class="league-link-area">
      <router-link :to="{ name: 'league', params: { leagueid: group.leagueID, year: currentYear } }">View Linked League</router-link>
    </div>

    <div v-if="group.conferenceID" class="league-link-area">
      <router-link :to="{ name: 'conference', params: { conferenceid: group.conferenceID, year: currentYear } }">View Linked Conference</router-link>
    </div>

    <div v-if="activeQuarter" class="view-quarter-area">
      <b-button variant="primary" :to="{ name: 'royaleGroupQuarter', params: { groupid: groupid, year: activeQuarter.year, quarter: activeQuarter.quarter } }">
        View Current Quarter Standings ({{ activeQuarter.year }}-Q{{ activeQuarter.quarter }})
      </b-button>
    </div>

    <hr />

    <section v-if="isManager && group.groupType === 'Manual'" class="manager-actions">
      <h2>Manager Actions</h2>
      <b-button variant="primary" v-b-modal.royaleGroupInviteLinksModal>Invite Links</b-button>
      <royale-group-invite-links-modal :groupid="groupid" />
      <hr />
    </section>

    <section>
      <h2>Members</h2>
      <b-table v-if="members && members.length > 0" striped bordered small responsive v-model:sort-by="sortBy" :items="members" :fields="memberFields">
        <template #cell(displayName)="data">
          <router-link :to="{ name: 'royaleHistory', params: { userid: data.item.userID } }">{{ data.item.displayName }}</router-link>
        </template>
        <template #cell(averageRankWithinGroup)="data">
          <template v-if="data.item.averageRankWithinGroup != null">{{ formatAverageRank(data.item.averageRankWithinGroup) }}</template>
          <template v-else>--</template>
        </template>
        <template #cell(averageRankOverall)="data">
          <template v-if="data.item.averageRankOverall != null">{{ formatAverageRank(data.item.averageRankOverall) }}</template>
          <template v-else>--</template>
        </template>
        <template #cell(actions)="data">
          <b-button
            v-if="data.item.userID !== group.managerUserID"
            size="sm"
            variant="danger"
            :disabled="submit.isBusy"
            class="remove-member-button position-relative"
            @click="removeMember(data.item.userID)">
            Remove
            <span class="visually-hidden">{{ data.item.displayName }}</span>
          </b-button>
        </template>
      </b-table>
      <p v-else>No members yet.</p>
    </section>

    <div v-if="isMemberNotManager && group.groupType === 'Manual'" class="leave-area">
      <b-button variant="outline-danger" :disabled="submit.isBusy" @click="leaveGroup">Leave Group</b-button>
    </div>
  </div>
  <loadingSpinner v-else-if="!load.errorInfo" />
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import type { BTableSortBy, TableField } from 'bootstrap-vue-next';

import {
  royaleGroupClient,
  type JoinRoyaleGroupWithInviteLinkRequest,
  type RemoveRoyaleGroupMemberRequest,
  type RoyaleGroupMemberListItemViewModel,
  type RoyaleGroupViewModel,
  type RoyaleYearQuarterViewModel
} from '@/api/clients';
import { numericComparer } from '@/globalFunctions';
import { useAuthStore } from '@/store/authStore';
import { useConfirm } from '@/utilities/confirm';
import { formatMemberCount } from '@/utilities/formatters';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import RoyaleGroupInviteLinksModal from '@/components/royale/modals/royaleGroupInviteLinksModal.vue';
import { useRequest } from '@/composables/useRequest';

definePage({
  name: 'royaleGroup',
  path: '/royale-group/:groupid',
  meta: {
    title: 'Royale Group',
    isPublic: true
  },
  props: true
});

interface RoyaleGroupData {
  group: RoyaleGroupViewModel | null;
  members: RoyaleGroupMemberListItemViewModel[] | null;
  activeQuarter: RoyaleYearQuarterViewModel | null;
  joined: boolean;
  sortBy: BTableSortBy[];
}

export default defineComponent({
  setup() {
    const displayNameField: TableField<RoyaleGroupMemberListItemViewModel> = { key: 'displayName', label: 'Player Name', thClass: 'bg-primary' };
    const quartersParticipatedField: TableField<RoyaleGroupMemberListItemViewModel> = {
      key: 'quartersParticipated',
      label: 'Quarters Played',
      thClass: 'bg-primary',
      tdClass: 'text-end',
      sortable: true
    };
    const averageRankField: TableField<RoyaleGroupMemberListItemViewModel> = {
      key: 'averageRankWithinGroup',
      label: 'Avg. Rank (Within Group)',
      thClass: 'bg-primary',
      tdClass: 'text-end',
      sortable: true,
      sortCompare: numericComparer
    };
    const averageRankOverallField: TableField<RoyaleGroupMemberListItemViewModel> = {
      key: 'averageRankOverall',
      label: 'Avg. Rank (Overall)',
      thClass: 'bg-primary',
      tdClass: 'text-end',
      sortable: true,
      sortCompare: numericComparer
    };
    const totalPointsField: TableField<RoyaleGroupMemberListItemViewModel> = {
      key: 'totalPoints',
      label: 'Total Points',
      thClass: 'bg-primary',
      tdClass: 'text-end',
      sortable: true,
      sortCompare: numericComparer
    };
    const actionField: TableField<RoyaleGroupMemberListItemViewModel> = { key: 'actions', label: 'Actions', thClass: 'bg-primary', thStyle: 'width: 1%' };

    return {
      confirm: useConfirm(),
      load: useRequest(),
      submit: useRequest(),
      join: useRequest(),
      displayNameField,
      quartersParticipatedField,
      averageRankField,
      averageRankOverallField,
      totalPointsField,
      actionField
    };
  },
  components: { RoyaleGroupInviteLinksModal, LoadingSpinner },
  props: {
    groupid: { type: String, required: true }
  },
  data(): RoyaleGroupData {
    return {
      group: null,
      members: null,
      activeQuarter: null,
      joined: false,
      sortBy: [{ key: 'averageRankWithinGroup', order: 'asc' }]
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isAuth']),
    memberFields(): TableField<RoyaleGroupMemberListItemViewModel>[] {
      const statsFields = [this.displayNameField, this.quartersParticipatedField, this.averageRankField, this.averageRankOverallField, this.totalPointsField];
      if (this.isManager && this.showManagerActions) {
        return [...statsFields, this.actionField];
      }
      return statsFields;
    },
    isManager(): boolean {
      const authStore = useAuthStore();
      return this.isAuth && this.group !== null && !!this.group.managerUserID && authStore.userInfo?.userID === this.group.managerUserID;
    },
    showManagerActions(): boolean {
      return this.group?.groupType === 'Manual';
    },
    isMember(): boolean {
      if (!this.isAuth || !this.members) return false;
      const authStore = useAuthStore();
      return this.members.some((m) => m.userID === authStore.userInfo?.userID);
    },
    isMemberNotManager(): boolean {
      if (!this.isAuth || !this.group || !this.members) return false;
      const authStore = useAuthStore();
      const uid = authStore.userInfo?.userID;
      return uid !== this.group.managerUserID && this.members.some((m) => m.userID === uid);
    },
    pendingInviteCode(): string | null {
      const inviteCode = this.$route.query.inviteCode;
      if (typeof inviteCode !== 'string') {
        return null;
      }
      return inviteCode || null;
    },
    currentYear(): number {
      return new Date().getFullYear();
    }
  },
  watch: {
    async groupid() {
      this.group = null;
      this.members = null;
      this.activeQuarter = null;
      this.joined = false;
      await this.fetchData();
    }
  },
  async created() {
    await this.fetchData();
  },
  methods: {
    formatMemberCount,
    formatAverageRank(value: number): string {
      return value.toFixed(2);
    },
    async fetchData(): Promise<void> {
      const result = await this.load.makeRequest(() => royaleGroupClient.getRoyaleGroupData(this.groupid), 'Something went wrong when fetching this royale group.');
      if (!result.ok) {
        return;
      }

      this.group = result.value.group;
      this.members = result.value.members;
      this.activeQuarter = result.value.activeQuarter;
    },
    async removeMember(userID: string): Promise<void> {
      const confirmed = await this.confirm('Are you sure you want to remove this member?');
      if (!confirmed) return;
      const request: RemoveRoyaleGroupMemberRequest = { groupID: this.groupid, userID };
      const result = await this.submit.makeRequest(() => royaleGroupClient.removeMember(request), 'Something went wrong when removing that member.');
      if (result.ok) {
        await this.fetchData();
      }
    },
    async leaveGroup(): Promise<void> {
      const confirmed = await this.confirm('Are you sure you want to leave this group?');
      if (!confirmed) return;
      const result = await this.submit.makeRequest(() => royaleGroupClient.leaveGroup(this.groupid), 'Something went wrong when leaving this royale group.');
      if (result.ok) {
        this.$router.push({ name: 'criticsRoyale' });
      }
    },
    async joinViaInviteLink(): Promise<void> {
      if (!this.pendingInviteCode) {
        return;
      }

      const request: JoinRoyaleGroupWithInviteLinkRequest = { inviteCode: this.pendingInviteCode };
      this.joined = false;
      const result = await this.join.makeRequest(() => royaleGroupClient.joinWithInviteLink(request), 'Failed to join group.');
      if (result.ok) {
        this.joined = true;
        this.$router.replace({ query: {} });
        await this.fetchData();
      }
    }
  }
});
</script>

<style scoped>
.publisher-header {
  margin-top: 10px;
  border: 2px solid var(--bs-primary);
  padding-left: 5px;
}

.publisher-name {
  display: block;
  max-width: 100%;
  word-wrap: break-word;
}

.view-quarter-area {
  margin: 10px 0;
}

.league-link-area {
  margin: 5px 0;
}

.manager-actions {
  margin: 15px 0;
}

.leave-area {
  margin-top: 20px;
}

.remove-member-button {
  width: 80px;
}
</style>
