<template>
  <template v-if="pendingDraft">
    <template v-if="pendingDraftCalloutVisible">
      <!-- Main status banner: warning if not ready, success if ready -->
      <div :class="bannerClass">
        <!-- Not ready -->
        <template v-if="!pendingDraft.readyToDraft">
          <p v-if="pendingDraftIsFirst" class="banner-title mb-2">This year is not active yet!</p>
          <p v-else class="banner-title mb-2">
            The next draft —
            <strong>{{ pendingDraft.name }}</strong>
            — isn't ready to start yet.
          </p>
          <ul>
            <li v-for="error in pendingDraft.startDraftErrors" :key="error">{{ error }}</li>
          </ul>
          <p v-if="pendingDraftIsFirst && isManager">
            Please note that once you start the draft, you can no longer add/remove players. Please make sure that everyone who wants to play this year joins beforehand.
          </p>
          <div class="button-row">
            <b-button v-if="mustSetDraftOrder && isManager" v-b-modal="'edit-draft-order-form'" variant="success">Set Draft Order</b-button>
            <b-button v-if="!pendingDraftIsFirst && isManager" variant="secondary" :to="manageDraftsRoute">Manage Drafts</b-button>
          </div>
        </template>

        <!-- Ready to start -->
        <template v-if="pendingDraft.readyToDraft && !requiredLeague.outstandingInvite">
          <template v-if="isManager">
            <p v-if="pendingDraftIsFirst">Things are all set to get started!</p>
            <p v-else>
              <strong>{{ pendingDraft.name }}</strong>
              is ready to go!
            </p>
            <p v-if="pendingDraftIsFirst">
              Please note that once you start the draft, you can no longer add/remove players. Please make sure that everyone who wants to play this year joins beforehand.
            </p>
            <b-button v-b-modal="'start-draft-modal'" variant="primary">Start Drafting!</b-button>
          </template>
          <template v-else>
            <p v-if="pendingDraftIsFirst">Things are all set! The league manager can choose when to begin the draft.</p>
            <p v-else>
              <strong>{{ pendingDraft.name }}</strong>
              is ready to go! The league manager can choose when to begin.
            </p>
          </template>
        </template>

        <!-- Imminent / scheduled line — shown inside the banner regardless of ready/not-ready -->
        <p v-if="showImminentLine" class="mt-2">
          <template v-if="pendingDraft.draftOrderSet && pendingDraftIsToday">Scheduled for <em>today</em>. The draft order is set.</template>
          <template v-else-if="!pendingDraft.draftOrderSet && pendingDraftIsToday">Scheduled for <em>today</em>.</template>
          <template v-else-if="pendingDraft.draftOrderSet && scheduledDateDisplay && !pendingDraftIsOverdue">Scheduled for {{ scheduledDateDisplay }}. The draft order is set.</template>
          <template v-else-if="pendingDraft.draftOrderSet">Draft order is set.</template>
          <template v-else-if="scheduledDateDisplay && !pendingDraftIsOverdue">Scheduled for {{ scheduledDateDisplay }}.</template>
        </p>
      </div>

      <!-- Soft reminder: scheduled date has passed without starting -->
      <div v-if="pendingDraftIsOverdue" class="alert alert-secondary">
        <span v-if="pendingDraftIsFirst">This draft was scheduled for {{ scheduledDateDisplay }} but hasn't started yet.</span>
        <span v-else>
          <strong>{{ pendingDraft.name }}</strong>
          was scheduled for {{ scheduledDateDisplay }} but hasn't started yet.
        </span>
        <span v-if="isManager">
          You can start it above or
          <router-link :to="manageDraftsRoute">reschedule it on the Manage Drafts page</router-link>
          whenever you're ready — there's no hard deadline.
        </span>
        <span v-else>The league manager can start or reschedule whenever they're ready.</span>
      </div>
    </template>

    <!-- Dropped games that no later draft will replace -->
    <div v-if="unfilledSlots && isManager" id="unfilledSlotsReminder" class="alert alert-secondary">
      STEVEWRITES {{ unfilledSlots.openSlots }} {{ unfilledSlots.gamesLeftToDraft }}
      <router-link :to="manageDraftsRoute">Manage Drafts</router-link>
    </div>

    <!-- Soft nudge: no scheduled date and not yet imminent -->
    <div v-if="!pendingDraft.scheduledDate && !pendingDraftIsImminent && isManager && !activeDraft && !requiredLeagueYear.supportedYear.finished" class="alert alert-secondary">
      There is no scheduled date set for this draft —
      <router-link :to="manageDraftsRoute">set one on the Manage Drafts page</router-link>
      to help the players plan ahead.
    </div>
  </template>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import { type RouteLocationRaw } from 'vue-router';
import { DateTime } from 'luxon';

import { useLeagueStore } from '@/store/leagueStore';
import { slotsLeftUnfilled, type UnfilledSlots } from '@/utilities/draftSlots';

export default defineComponent({
  computed: {
    ...mapState(useLeagueStore, [
      'requiredLeagueYear',
      'requiredLeague',
      'pendingDraft',
      'activeDraft',
      'isManager',
      'pendingDraftIsFirst',
      'pendingDraftIsToday',
      'pendingDraftIsOverdue',
      'pendingDraftIsImminent',
      'pendingDraftCalloutVisible'
    ]),
    bannerClass(): string {
      return this.pendingDraft?.readyToDraft ? 'alert alert-success' : 'alert alert-warning';
    },
    unfilledSlots(): UnfilledSlots | null {
      return slotsLeftUnfilled(this.requiredLeagueYear);
    },
    mustSetDraftOrder(): boolean {
      return (this.pendingDraft?.readyToSetDraftOrder ?? false) && (this.pendingDraft?.startDraftErrors ?? []).includes('You must set the draft order.');
    },
    showImminentLine(): boolean {
      if (!this.pendingDraft || !this.pendingDraftIsImminent) return false;
      return this.pendingDraft.draftOrderSet || (!!this.scheduledDateDisplay && !this.pendingDraftIsOverdue);
    },
    scheduledDateDisplay(): string | null {
      if (!this.pendingDraft?.scheduledDate) return null;
      return DateTime.fromISO(this.pendingDraft.scheduledDate).toFormat('MMMM d, yyyy');
    },
    manageDraftsRoute(): RouteLocationRaw {
      return { name: 'manageDrafts', params: { leagueid: this.requiredLeague.leagueID, year: this.requiredLeagueYear.year } };
    }
  }
});
</script>

<style scoped>
.banner-title {
  font-size: 20px;
}
</style>
