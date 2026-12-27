<template>
  <section :id="'publisher-' + publisher.publisherID" class="player-summary bg-secondary" :class="{ 'publisher-is-next': publisher.nextToDraft }">
    <div class="publisher-player-names">
      <div class="publisher-name-and-icon">
        <span v-if="publisher.publisherIcon && iconIsValid" class="publisher-icon">
          {{ publisher.publisherIcon }}
        </span>
        <div>
          <h2 class="publisher-name">
            {{ publisher.publisherName }}
          </h2>
          <div v-if="publisher.publisherSlogan" class="publisher-slogan">"{{ publisher.publisherSlogan }}"</div>
          <div v-if="!modelLines" v-show="!renderingSnapshot" class="publisher-links">
            <router-link :to="{ name: 'publisher', params: { publisherid: publisher.publisherID } }">
              <font-awesome-icon icon="info-circle" />
              Details
              <span class="visually-hidden">{{ publisher.publisherName }}</span>
            </router-link>
            <button v-if="userIsPublisher && isPlusUser" type="button" class="link-button" @click="sharePublisher">
              <font-awesome-icon icon="share-alt" />
              Share
            </button>
          </div>
        </div>
      </div>
      <div class="player-name">
        <dl class="label-value-list mb-0">
          <div>
            <dt>Player:</dt>
            <dd>{{ publisher.playerName }}</dd>
          </div>
        </dl>
      </div>
    </div>
    <div class="publisher-stats-container">
      <dl class="publisher-stats">
        <div class="publisher-stat">
          <dt class="stat-label">Budget</dt>
          <dd class="stat-value">{{ formatCurrency(publisher.budget, 0) }}</dd>
        </div>
        <div class="publisher-stat">
          <dt class="stat-label">Released</dt>
          <dd class="stat-value">{{ publisher.gamesReleased }}</dd>
        </div>
        <div class="publisher-stat">
          <dt class="stat-label">Expecting</dt>
          <dd class="stat-value">{{ publisher.gamesWillRelease }}</dd>
        </div>
      </dl>
      <div v-if="hasAnyDrops" class="publisher-stats-drops">
        <div class="drops-remaining-label">Available Drops</div>
        <dl class="publisher-stats">
          <div v-if="publisher.willReleaseDroppableGames !== 0" class="publisher-stat">
            <dt class="stat-label">Will Release</dt>
            <dd class="stat-value">{{ dropStatus(publisher.willReleaseGamesDropped, publisher.willReleaseDroppableGames) }}</dd>
          </div>
          <div v-if="publisher.willNotReleaseDroppableGames !== 0" class="publisher-stat">
            <dt class="stat-label">Won't Release</dt>
            <dd class="stat-value">{{ dropStatus(publisher.willNotReleaseGamesDropped, publisher.willNotReleaseDroppableGames) }}</dd>
          </div>
          <div v-if="publisher.unrestrictedReleaseStatusDroppableGames !== 0" class="publisher-stat">
            <dt class="stat-label">Any Unreleased</dt>
            <dd class="stat-value">{{ dropStatus(publisher.unrestrictedReleaseStatusGamesDropped, publisher.unrestrictedReleaseStatusDroppableGames) }}</dd>
          </div>
          <div v-if="publisher.superDropsAvailable !== 0" class="publisher-stat">
            <dt class="stat-label">Super Drops</dt>
            <dd class="stat-value">{{ publisher.superDropsAvailable }}</dd>
          </div>
        </dl>
      </div>
    </div>
    <table class="table table-striped">
      <thead>
        <tr class="bg-secondary">
          <th scope="col" colspan="2">Game</th>
          <th scope="col" class="score-column">Critic</th>
          <th scope="col" class="score-column">Points</th>
        </tr>
      </thead>
      <tbody>
        <minimalPlayerGameSlotRow
          v-for="gameSlot in gameSlots"
          :key="gameSlot.leagueSlot.leagueSlotID"
          :game-slot="gameSlot"
          :league-year="leagueYear"
          :show-projections="showProjections"
          :model-line="modelLines?.[gameSlot.leagueSlot.leagueSlotID]"></minimalPlayerGameSlotRow>
        <tr class="minimal-game-row">
          <th scope="row" colspan="2" class="total-description">
            <span v-if="!showProjections" class="total-description-text">
              Total Fantasy Points
              <font-awesome-icon v-if="showRoundingWarning" v-b-popover.hover.focus="roundingWarning" color="white" size="lg" icon="exclamation-triangle" />
            </span>
            <span v-else class="total-description-text">Projected Fantasy Points</span>
          </th>
          <td v-if="!showProjections" class="total-column bg-success" colspan="2">{{ formatScore(publisher.totalFantasyPoints, decimalsToShow) }}</td>
          <td v-else class="total-column bg-info" colspan="2">
            <em>~{{ formatScore(publisher.totalProjectedPoints, decimalsToShow) }}</em>
          </td>
        </tr>
      </tbody>
    </table>
  </section>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';

import type { PublisherSlotViewModel, PublisherViewModel } from '@/api/clients';
import { orderBy, publisherIconIsValid } from '@/globalFunctions';
import { useAuthStore } from '@/store/authStore';
import type { GameTableLeagueYear } from '@/types/gameTableLeagueYear';
import type { PopoverContent } from '@/types/vueTypes';
import { formatCurrency, formatScore } from '@/utilities/formatters';
import type { ModelSlotLine } from '@/utilities/modelPublisher';
import { shareElementAsImage } from '@/utilities/shareImage';
import MinimalPlayerGameSlotRow from '@/components/league/gameTables/minimalPlayerGameSlotRow.vue';

interface MinimalPlayerGameTableData {
  renderingSnapshot: boolean;
}

export default defineComponent({
  setup() {
    const roundingWarning: PopoverContent = {
      title: "Why aren't these points adding up correctly?",
      body:
        'Points displayed in this table are rounded, and may not add up the way they appear. You can choose to turn on decimal points in the "Manage Account" page. ' +
        'Note: points are calculated to 4 decimal points no matter your display option.'
    };

    return { roundingWarning };
  },
  components: {
    MinimalPlayerGameSlotRow
  },
  props: {
    publisher: { type: Object as PropType<PublisherViewModel>, required: true },
    leagueYear: { type: Object as PropType<GameTableLeagueYear>, required: true },
    showProjections: { type: Boolean },
    draftOrderView: { type: Boolean },
    // For a publisher made up on a settings page, which has no page of its own to link to or share: what each slot shows.
    modelLines: { type: Object as PropType<Record<string, ModelSlotLine>>, default: undefined }
  },
  data(): MinimalPlayerGameTableData {
    return {
      renderingSnapshot: false
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isPlusUser', 'userInfo', 'decimalsToShow']),
    userIsPublisher(): boolean {
      return !!this.userInfo && this.publisher.userID === this.userInfo.userID;
    },
    gameSlots(): PublisherSlotViewModel[] {
      if (!this.draftOrderView) {
        return this.publisher.gameSlots;
      }

      return orderBy(this.publisher.gameSlots, (x) => `${x.leagueSlot.counterPick ? '1' : '0'}-${x.publisherGame?.timestamp ?? 'Z' + String(x.leagueSlot.slotNumber).padStart(4, '0')}`);
    },
    iconIsValid(): boolean {
      return publisherIconIsValid(this.publisher.publisherIcon);
    },
    hasAnyDrops(): boolean {
      if (this.publisher.superDropsAvailable > 0) {
        return true;
      }
      if (
        (this.leagueYear.settings.willReleaseDroppableGames === -1 && this.leagueYear.settings.willNotReleaseDroppableGames === -1) ||
        this.leagueYear.settings.unrestrictedReleaseStatusDroppableGames === -1
      ) {
        return false;
      }
      return (
        this.leagueYear.settings.willReleaseDroppableGames > 0 || this.leagueYear.settings.willNotReleaseDroppableGames > 0 || this.leagueYear.settings.unrestrictedReleaseStatusDroppableGames > 0
      );
    },
    showRoundingWarning(): boolean {
      if (this.userInfo?.showDecimalPoints) {
        return false;
      }

      const roundedTotal = Math.round(this.publisher.totalFantasyPoints);
      const fantasyPoints = this.publisher.games.map((x) => x.fantasyPoints);
      const roundedFantasyPoints = fantasyPoints.map((x) => Math.round(x ?? 0));
      let roundedSum = roundedFantasyPoints.reduce((partialSum, a) => partialSum + a, 0);
      roundedSum += this.getEmptyCounterPickSlotPoints;
      return roundedTotal !== roundedSum;
    },
    getEmptyCounterPickSlotPoints(): number {
      if (!this.leagueYear.supportedYear.finished) {
        return 0;
      }

      const emptyCounterPickSlots = this.publisher.gameSlots.filter((x) => x.leagueSlot.counterPick && !x.publisherGame);
      const points = emptyCounterPickSlots.length * -15;
      return points;
    }
  },
  methods: {
    formatCurrency,
    formatScore,
    dropStatus(dropped: number, droppable: number): string {
      if (droppable === -1) {
        return '\u221E';
      }
      return droppable - dropped + '/' + droppable;
    },
    async sharePublisher(): Promise<void> {
      this.renderingSnapshot = true;
      try {
        await this.$nextTick();
        await shareElementAsImage(this.$el, 'myPublisher.png', 'My Fantasy Critic Publisher', window.devicePixelRatio);
      } finally {
        this.renderingSnapshot = false;
      }
    }
  }
});
</script>

<style scoped>
.player-summary {
  margin-bottom: 10px;
  border: 2px solid var(--bs-gray-600);
  padding: 0;
}

.publisher-is-next {
  border-color: #45621d;
  border-width: 5px;
  border-style: solid;
  padding: 0;
}

.player-summary table {
  margin-bottom: 0;
}

.publisher-player-names {
  margin: 15px;
  margin-bottom: 0;
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
}

.publisher-name-and-icon {
  display: flex;
  align-items: center;
}

.publisher-name {
  margin: 0;
  font-weight: bold;
  font-size: 1.3em;
  line-height: inherit;
  color: white;
  word-break: break-word;
}

.publisher-links {
  display: flex;
  flex-wrap: wrap;
  column-gap: 1rem;
}

.publisher-icon {
  font-size: 50px;
  line-height: 50px;
  padding-bottom: 5px;
}

.player-name {
  color: white;
  font-weight: bold;
}

.publisher-stats-container {
  margin-top: 3px;
  background-color: rgba(0, 0, 0, 0.25);
  border-top: 1px solid rgba(255, 255, 255, 0.1);
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
}

.publisher-stats {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-around;
  margin: 0;
  padding-top: 4px;
  padding-bottom: 4px;
}

.publisher-stats-drops {
  padding-top: 4px;
  padding-bottom: 4px;
  background-color: rgba(0, 0, 0, 0.2);
  border-top: 1px solid rgba(255, 255, 255, 0.1);
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
}

.drops-remaining-label {
  width: 100%;
  font-size: 10px;
  color: rgba(255, 255, 255, 0.75);
  text-transform: uppercase;
  letter-spacing: 1px;
  margin-bottom: 0;
  text-align: center;
  font-weight: bold;
}

.publisher-stats-drops .publisher-stats {
  padding: 0;
}

.publisher-stats-drops .publisher-stat {
  padding: 0px 4px;
  min-width: 80px;
}

.publisher-stats-drops .stat-label {
  max-width: 100px;
}

/* The label comes first for a screen reader, the value first on screen. */
.publisher-stat {
  display: flex;
  flex-direction: column-reverse;
  align-items: center;
  flex: 1;
  min-width: 60px;
  padding: 2px 4px;
  position: relative;
}

.publisher-stat + .publisher-stat::before {
  content: '';
  position: absolute;
  left: 0;
  top: 10%;
  height: 80%;
  width: 1px;
  background-color: rgba(255, 255, 255, 0.15);
}

.stat-label {
  font-weight: normal;
  font-size: 9px;
  color: rgba(255, 255, 255, 0.6);
  text-transform: uppercase;
  letter-spacing: 0.5px;
  margin-bottom: 1px;
  text-align: center;
  line-height: 1.2;
  max-width: 80px;
}

.stat-value {
  margin: 0;
  font-size: 12px;
  font-weight: bold;
  color: white;
}

.publisher-slogan {
  font-size: 15px;
}

.player-summary table th {
  border-top: none;
}

/* The game rows are minimalPlayerGameSlotRow's, so their cells need :deep(). */
.player-summary table :deep(td) {
  border: 1px solid var(--bs-border-color);
}

.player-summary table thead tr th {
  height: 35px;
  padding: 5px;
}

.player-summary table tbody :deep(td),
.player-summary table tbody th {
  height: 35px;
  padding: 5px;
}

.player-summary table tbody th {
  border: 1px solid var(--bs-border-color);
}

.score-column {
  width: 30px;
  text-align: center;
  font-weight: bold;
  height: 20px;
  line-height: 20px;
}

.total-description {
  vertical-align: middle;
}

.total-description-text {
  float: right;
  text-align: right;
  display: table-cell;
  vertical-align: middle;
  font-weight: bold;
  font-size: 20px;
}

.total-column {
  text-align: center;
  font-weight: bold;
  font-size: 25px;
}
</style>
