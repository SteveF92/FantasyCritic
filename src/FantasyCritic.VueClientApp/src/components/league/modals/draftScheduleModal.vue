<template>
  <responsiveModal id="draft-schedule-modal" size="lg" title="Draft Schedule" no-footer>
    <table class="table table-bordered table-striped card-table">
      <thead>
        <tr class="bg-primary">
          <th scope="col">#</th>
          <th scope="col">Name</th>
          <th scope="col">Scheduled Date</th>
          <th scope="col">Date Held</th>
          <th scope="col">Games / CPKs</th>
          <th scope="col">Status</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="draft in requiredLeagueYear.drafts" :key="draft.draftID">
          <!-- The cards on a phone are in order, under their names. -->
          <td class="d-none d-md-table-cell">{{ draft.draftNumber }}</td>
          <td class="card-table-title">{{ draft.name }}</td>
          <td data-label="Scheduled Date">{{ draft.scheduledDate || '—' }}</td>
          <td data-label="Date Held">{{ getDateHeld(draft) ?? '—' }}</td>
          <td data-label="Games / CPKs">{{ draft.gamesToDraft }} / {{ draft.counterPicksToDraft }}</td>
          <td data-label="Status">
            <b-badge :variant="statusVariant(draft)">{{ statusLabel(draft) }}</b-badge>
          </td>
        </tr>
      </tbody>
    </table>
  </responsiveModal>
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';
import type { ColorVariant } from 'bootstrap-vue-next';

import type { LeagueDraftViewModel } from '@/api/clients';
import { useLeagueStore } from '@/store/leagueStore';
import { getDateHeld } from '@/utilities/draftStart';
import ResponsiveModal from '@/components/generic/responsiveModal.vue';

const statusLabels: Record<string, string> = {
  NotStartedDraft: 'Not Started',
  Drafting: 'In Progress',
  DraftPaused: 'Paused',
  DraftFinal: 'Completed'
};

const statusVariants: Record<string, ColorVariant> = {
  NotStartedDraft: 'secondary',
  Drafting: 'success',
  DraftPaused: 'warning',
  DraftFinal: 'info'
};

export default defineComponent({
  components: {
    ResponsiveModal
  },
  computed: {
    ...mapState(useLeagueStore, ['requiredLeagueYear'])
  },
  methods: {
    getDateHeld,
    statusLabel(draft: LeagueDraftViewModel): string {
      return statusLabels[draft.playStatus] ?? draft.playStatus;
    },
    statusVariant(draft: LeagueDraftViewModel): ColorVariant {
      return statusVariants[draft.playStatus] ?? 'secondary';
    }
  }
});
</script>
