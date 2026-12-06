<template>
  <b-modal :id="`leagueOptionsModal_${optionsKey}`" v-model="open" title="League Options" size="xl" fullscreen="md" no-footer>
    <div class="options">
      <div class="options-columns">
        <div class="options-column">
          <section>
            <h3>Publisher Composition</h3>
            <dl class="label-value-list">
              <div>
                <dt>Total Standard Games:</dt>
                <dd>{{ rosterCount(leagueYearOptions.standardGames, onlyDraft?.gamesToDraft) }}</dd>
              </div>
              <div>
                <dt>Total Counter Picks:</dt>
                <dd>{{ rosterCount(leagueYearOptions.counterPicks, onlyDraft?.counterPicksToDraft) }}</dd>
              </div>
              <div>
                <dt>Special Game Slots:</dt>
                <dd>{{ leagueYearOptions.specialGameSlots.length > 0 ? leagueYearOptions.specialGameSlots.length : 'None' }}</dd>
              </div>
            </dl>
          </section>

          <section v-if="drafts.length > 1">
            <h3>Drafts</h3>
            <dl class="label-value-list">
              <div v-for="draft in drafts" :key="draft.draftID">
                <dt>{{ draft.name }}:</dt>
                <dd>{{ draft.gamesToDraft }} Standard Games, {{ draft.counterPicksToDraft }} Counter Picks</dd>
              </div>
            </dl>
          </section>

          <section>
            <h3>Eligibility Settings</h3>
            <dl class="label-value-list">
              <div>
                <dt>Banned Tags:</dt>
                <dd v-if="leagueYearOptions.tags.banned.length > 0" class="banned-tags">
                  <masterGameTagBadge v-for="tag in leagueYearOptions.tags.banned" :key="tag" :tag-name="tag" short></masterGameTagBadge>
                </dd>
                <dd v-else>None</dd>
              </div>
            </dl>
          </section>

          <section>
            <h3>Bidding Settings</h3>
            <dl class="label-value-list">
              <div>
                <dt>Bidding System:</dt>
                <dd>{{ selectTextFromPossibleOptions(leagueYearOptions.pickupSystem, possibleLeagueOptions.pickupSystems) }}</dd>
              </div>
              <div>
                <dt>Minimum Bid Amount:</dt>
                <dd>{{ leagueYearOptions.minimumBidAmount }}</dd>
              </div>
            </dl>
          </section>
        </div>

        <div class="options-column">
          <section>
            <h3>Game Dropping Settings</h3>
            <dl class="label-value-list">
              <div>
                <dt>Number of Droppable Games:</dt>
                <dd class="sub-list">
                  <dl class="label-value-list">
                    <div>
                      <dt>Will Release:</dt>
                      <dd>{{ droppableCount(leagueYearOptions.unlimitedWillReleaseDroppableGames, leagueYearOptions.willReleaseDroppableGames) }}</dd>
                    </div>
                    <div>
                      <dt>Will Not Release:</dt>
                      <dd>{{ droppableCount(leagueYearOptions.unlimitedWillNotReleaseDroppableGames, leagueYearOptions.willNotReleaseDroppableGames) }}</dd>
                    </div>
                    <div>
                      <dt>Any Unreleased:</dt>
                      <dd>{{ droppableCount(leagueYearOptions.unlimitedUnrestrictedReleaseStatusDroppableGames, leagueYearOptions.unrestrictedReleaseStatusDroppableGames) }}</dd>
                    </div>
                  </dl>
                </dd>
              </div>
              <div>
                <dt>Drop Only Drafted Games:</dt>
                <dd>{{ formatYesNo(leagueYearOptions.dropOnlyDraftGames) }}</dd>
              </div>
              <div>
                <dt>Automatic Super Drops:</dt>
                <dd>
                  {{ formatYesNo(leagueYearOptions.grantSuperDrops) }}
                  <template v-if="leagueYearOptions.grantSuperDrops && superDropPointCutoff">(Point Cutoff: {{ formatScore(superDropPointCutoff, 2) }})</template>
                </dd>
              </div>
              <div>
                <dt>Counter Picks Block Drops:</dt>
                <dd>{{ formatYesNo(leagueYearOptions.counterPicksBlockDrops) }}</dd>
              </div>
            </dl>
          </section>

          <section>
            <h3>Trade Settings</h3>
            <dl class="label-value-list">
              <div>
                <dt>Trading System:</dt>
                <dd>{{ selectTextFromPossibleOptions(leagueYearOptions.tradingSystem, possibleLeagueOptions.tradingSystems) }}</dd>
              </div>
            </dl>
          </section>

          <section v-if="league">
            <h3>Other Options</h3>
            <dl class="label-value-list">
              <div>
                <dt>Public League:</dt>
                <dd>{{ formatYesNo(league.publicLeague) }}</dd>
              </div>
              <div>
                <dt>Custom Rules League:</dt>
                <dd>{{ formatYesNo(league.customRulesLeague) }}</dd>
              </div>
              <div>
                <dt>Test League:</dt>
                <dd>{{ formatYesNo(league.testLeague) }}</dd>
              </div>
            </dl>
          </section>
        </div>
      </div>

      <section class="topic-break">
        <h3>
          <button v-b-toggle="advancedID" type="button" class="collapse-toggle">
            Advanced Settings
            <span class="collapse-opened"><font-awesome-icon icon="caret-down" /></span>
            <span class="collapse-closed"><font-awesome-icon icon="caret-left" /></span>
          </button>
        </h3>
        <b-collapse :id="advancedID">
          <dl class="label-value-list advanced-list">
            <div>
              <dt>Scoring Rule:</dt>
              <dd>{{ selectTextFromPossibleOptions(leagueYearOptions.scoringSystem, possibleLeagueOptions.scoringSystems) }}</dd>
            </div>
            <div>
              <dt>Tiebreak System:</dt>
              <dd>{{ selectTextFromPossibleOptions(leagueYearOptions.tiebreakSystem, possibleLeagueOptions.tiebreakSystems) }}</dd>
            </div>
            <div>
              <dt>Game Release Rule:</dt>
              <dd>{{ selectTextFromPossibleOptions(leagueYearOptions.releaseSystem, possibleLeagueOptions.releaseSystems) }}</dd>
            </div>
            <div>
              <dt>Ineligible games on roster:</dt>
              <dd>{{ selectTextFromPossibleOptions(leagueYearOptions.ineligibleGameSystem, possibleLeagueOptions.ineligibleGameSystems) }}</dd>
            </div>
            <div v-if="leagueYearOptions.counterPickDeadline !== `${supportedYear.year}-12-31`">
              <dt>Counter Pick Deadline:</dt>
              <dd>{{ formatLongDate(leagueYearOptions.counterPickDeadline) }}</dd>
            </div>
            <div v-if="leagueYearOptions.mightReleaseDroppableDate">
              <dt>Might Release Droppable Date:</dt>
              <dd>{{ formatLongDate(leagueYearOptions.mightReleaseDroppableDate) }}</dd>
            </div>
            <div>
              <dt>Allow Games to be moved into ineligible slots:</dt>
              <dd>{{ formatYesNo(leagueYearOptions.allowMoveIntoIneligible) }}</dd>
            </div>
          </dl>
        </b-collapse>
      </section>
    </div>
  </b-modal>
</template>

<script lang="ts">
import { defineComponent, ref, type PropType } from 'vue';
import { mapState } from 'pinia';

import { LeagueDraftViewModel, LeagueViewModel, LeagueYearSettingsResponse, SupportedYearViewModel } from '@/api/clients';
import { formatLongDate } from '@/globalFunctions';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { formatScore, formatYesNo, selectTextFromPossibleOptions } from '@/utilities/formatters';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';
import { useCloseOnBack } from '@/composables/useCloseOnBack';

export default defineComponent({
  setup() {
    const open = ref(false);
    useCloseOnBack(open);
    return { open };
  },
  components: {
    MasterGameTagBadge
  },
  props: {
    leagueYearOptions: { type: Object as PropType<LeagueYearSettingsResponse>, required: true },
    league: { type: Object as PropType<LeagueViewModel>, required: false },
    drafts: { type: Array as PropType<LeagueDraftViewModel[]>, required: false, default: () => [] },
    supportedYear: { type: Object as PropType<SupportedYearViewModel>, required: true },
    superDropPointCutoff: { type: Number, required: false }
  },
  computed: {
    ...mapState(useInterLeagueStore, ['possibleLeagueOptions']),
    optionsKey(): string {
      return `${this.leagueYearOptions.leagueID}-${this.leagueYearOptions.year}`;
    },
    advancedID(): string {
      return `leagueOptionsAdvanced_${this.optionsKey}`;
    },
    onlyDraft(): LeagueDraftViewModel | undefined {
      return this.drafts.length === 1 ? this.drafts[0] : undefined;
    }
  },
  methods: {
    formatLongDate,
    formatScore,
    formatYesNo,
    selectTextFromPossibleOptions,
    rosterCount(total: number, drafted: number | undefined): string {
      return drafted === undefined ? String(total) : `${total}, ${drafted} Drafted, ${total - drafted} Post-Draft`;
    },
    droppableCount(unlimited: boolean, count: number): string {
      return unlimited ? 'Unlimited' : String(count);
    }
  }
});
</script>

<style scoped>
/* Two columns by the modal's own width, which the window's doesn't tell: it may be full screen or a box. */
.options {
  container-type: inline-size;
}

.options-columns {
  display: grid;
  gap: 1rem 2rem;
}

.options-column {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

h3 {
  margin-bottom: 0.25rem;
  font-size: 1.25rem;
  color: var(--bs-primary);
}

.label-value-list {
  margin-bottom: 0;
}

.label-value-list div {
  display: block;
}

dt,
dd {
  display: inline;
}

dt {
  margin-right: 0.25rem;
}

.sub-list {
  display: block;
  padding-left: 1rem;
}

.banned-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 0.25rem;
}

.collapse-toggle {
  padding: 0;
  border: 0;
  background: none;
  font: inherit;
  color: inherit;
  text-align: inherit;
}

.advanced-list div {
  break-inside: avoid;
}

@container (min-width: 600px) {
  .options-columns {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .advanced-list {
    columns: 2;
    column-gap: 2rem;
  }
}
</style>
