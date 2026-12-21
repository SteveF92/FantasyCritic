<template>
  <section>
    <h2>Review + Create</h2>
    <div class="review-columns">
      <minimalPlayerGameTable :publisher="modelPublisher.publisher" :league-year="modelPublisher.leagueYear" :model-lines="modelPublisher.lines"></minimalPlayerGameTable>
      <div>
        <explainerBox>
          <p>
            Take this time to review the settings you have chosen. After you create the league, you will still be able to change these settings, but after you hold your draft, things get harder to
            change, from both a technical and fairness perspective.
          </p>
        </explainerBox>
        <div v-for="(draft, index) in drafts" :key="index" class="review-group">
          <h3 class="review-group-heading">{{ draft.name }}</h3>
          <dl class="label-value-list mb-0">
            <div v-if="draft.scheduledDate">
              <dt>Scheduled Date:</dt>
              <dd>{{ formatDateLong(draft.scheduledDate) }}</dd>
            </div>
            <div>
              <dt>Games to Draft:</dt>
              <dd>{{ draft.gamesToDraft }}</dd>
            </div>
            <div>
              <dt>Counter Picks to Draft:</dt>
              <dd>{{ draft.counterPicksToDraft }}</dd>
            </div>
            <div>
              <dt>Draft Style for Standard Games:</dt>
              <dd>{{ draft.standardGameDraftOrderMode }}</dd>
            </div>
            <div v-if="draft.counterPicksToDraft > 0">
              <dt>Draft Style for Counter Picks:</dt>
              <dd>{{ draft.counterPickDraftOrderMode }}</dd>
            </div>
          </dl>
        </div>

        <dl v-if="gameMode !== 'One Shot'" class="label-value-list review-group">
          <div v-if="settings.enableBids">
            <dt>Bidding System:</dt>
            <dd>{{ optionText(possibleLeagueOptions.pickupSystems, settings.pickupSystem) }}</dd>
          </div>
          <div v-else>
            <dt>Enable Bids:</dt>
            <dd>{{ formatYesNo(false) }}</dd>
          </div>
          <div>
            <dt>Trade Settings:</dt>
            <dd>{{ optionText(possibleLeagueOptions.tradingSystems, settings.tradingSystem) }}</dd>
          </div>
        </dl>
      </div>
    </div>
  </section>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';

import type { DraftSettingsRequest, LeagueYearSettingsRequest, SelectOptionViewModel } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { formatDateLong, formatYesNo } from '@/utilities/formatters';
import type { GameMode } from '@/utilities/leagueCreationPresets';
import { buildModelPublisher, type ModelPublisher } from '@/utilities/modelPublisher';
import ExplainerBox from '@/components/generic/explainerBox.vue';
import MinimalPlayerGameTable from '@/components/league/gameTables/minimalPlayerGameTable.vue';

export default defineComponent({
  components: {
    ExplainerBox,
    MinimalPlayerGameTable
  },
  props: {
    settings: { type: Object as PropType<LeagueYearSettingsRequest>, required: true },
    drafts: { type: Array as PropType<DraftSettingsRequest[]>, required: true },
    // A one shot league never has bids or trades, so the summary leaves them out.
    gameMode: { type: String as PropType<GameMode>, default: 'Standard' }
  },
  computed: {
    ...mapState(useAuthStore, ['userInfo']),
    ...mapState(useInterLeagueStore, ['possibleLeagueOptions']),
    modelPublisher(): ModelPublisher {
      return buildModelPublisher(this.settings, this.drafts, 'Example Publisher', this.userInfo?.displayName ?? '');
    }
  },
  methods: {
    formatDateLong,
    formatYesNo,
    optionText(options: SelectOptionViewModel[], value: string): string {
      return options.find((option) => option.value === value)?.text ?? value;
    }
  }
});
</script>

<style scoped>
.review-columns {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 22rem), 1fr));
  gap: 1.5rem;
  align-items: start;
}

.review-group {
  padding: 0.75rem 0;
  border-top: 1px solid var(--bs-border-color);
}

.review-group:last-child {
  border-bottom: 1px solid var(--bs-border-color);
}

.label-value-list dt {
  flex-shrink: 0;
}

.review-group-heading {
  margin-bottom: 0.25rem;
  font-size: 18px;
  font-weight: bold;
}
</style>
