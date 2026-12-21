<template>
  <span class="game-name-column" :class="{ 'model-game-name-column': modelLine }">
    <span class="game-name-side">
      <b-button
        v-if="moveMode && publisherGame && !heldSlot && gameSlot && !gameSlot.leagueSlot.counterPick"
        variant="danger"
        class="move-button outlined-text position-relative me-1"
        @click="holdGame">
        Move
        <span v-if="publisherGame" class="visually-hidden">{{ publisherGame.gameName }}</span>
      </b-button>
      <b-button v-if="heldSlot && gameSlot && !gameSlot.leagueSlot.counterPick" variant="success" class="move-button outlined-text me-1" @click="placeGame">Here</b-button>
      <slotTypeBadge v-if="gameSlot && (hasSpecialSlots || gameSlot.leagueSlot.counterPick)" :game-slot="gameSlot"></slotTypeBadge>
      <span v-if="!gameSlot" v-b-popover.hover.focus.top="droppedText" class="badge tag-badge dropped-badge mg-badge-text">
        <span aria-hidden="true">DRP</span>
        <span class="visually-hidden">{{ droppedText.title }}</span>
      </span>
      <span v-if="modelLine" class="model-game-name">{{ modelLine.gameName }}</span>
      <span v-if="publisherGame" class="master-game-popover">
        <masterGamePopover v-if="publisherGame.masterGame" :master-game="publisherGame.masterGame" :show-as-warning="gameSlot?.showWarningRow ?? false"></masterGamePopover>
        <span v-if="!publisherGame.masterGame">{{ publisherGame.gameName }}</span>
      </span>
    </span>

    <span v-if="publisherGame" class="game-info-side">
      <font-awesome-icon v-if="!publisherGame.masterGame" v-b-popover.hover.focus="unlinkedText" color="white" size="lg" icon="question-circle" />
      <font-awesome-icon v-if="publisherGame.masterGame && !publisherGame.willRelease" v-b-popover.hover.focus="willNotReleaseText" color="white" size="lg" icon="calendar-times" />
      <font-awesome-icon
        v-if="publisherGame.masterGame && publisherGame.willReleaseEarlyAccessOnly"
        v-b-popover.hover.focus="willReleaseEarlyAccessOnlyText"
        color="white"
        size="lg"
        icon="calendar-days" />
      <font-awesome-icon v-if="publisherGame.masterGame && publisherGame.masterGame.delayContention" v-b-popover.hover.focus="delayContentionText" color="white" size="lg" icon="balance-scale" />
      <font-awesome-icon v-if="publisherGame.counterPicked && !publisherGame.dropBlocked" v-b-popover.hover.focus="counterPickedText" color="white" size="lg" icon="crosshairs" />
      <font-awesome-icon v-if="publisherGame.counterPick && counterPickSourcePublisher" v-b-popover.hover.focus="counterPickSourceText" color="white" size="lg" icon="user" />
      <font-awesome-icon v-if="publisherGame.dropBlocked" v-b-popover.hover.focus="gameDropBlockedText" color="white" size="lg" icon="lock" />
      <font-awesome-icon
        v-if="publisherGame.masterGame && publisherGame.masterGame.showNote && publisherGame.masterGame.notes"
        v-b-popover.hover.focus="publisherGame.masterGame.notes"
        color="white"
        size="lg"
        icon="flag" />
      <template v-if="publisherGame.released && publisherGame.masterGame && !supportedYear.finished && !publisherGame.criticScore">
        <font-awesome-icon v-if="!publisherGame.masterGame.openCriticID" v-b-popover.hover.focus="needsOpenCriticPage" color="white" size="lg" icon="link-slash" />
        <font-awesome-icon v-else v-b-popover.hover.focus="needsMoreReviewsText" color="white" size="lg" icon="hourglass-half" />
      </template>

      <font-awesome-icon v-if="publisherGame.manualCriticScore" v-b-popover.hover.focus="manuallyScoredText" color="white" size="lg" icon="pen" />
      <b-popover v-if="gameSlot && !gameSlot.gameMeetsSlotCriteria && !gameSlot.gameIsCancelled" title="Ineligible Game" teleport-to="body">
        <template #target>
          <font-awesome-icon color="white" size="lg" icon="exclamation-triangle" />
        </template>
        <template v-if="gameSlot.gameEligibleInAnyLeagueSlot">
          <p>This game is not eligible for this slot. {{ ineligiblePointsText }}</p>
          <p>You can either move this game to a different slot, or, if your league disagrees with the tags this game has, you can override the tags for this game.</p>
        </template>
        <template v-else-if="gameSlot.ineligibleGameSystemValue === 'DroppableAsWillNotRelease'">
          <p>This game is ineligible in this league. {{ ineligiblePointsText }}</p>
          <p>Per your league settings, this game can be dropped using a <strong>Will Not Release</strong> drop.</p>
        </template>
        <template v-else-if="gameSlot.ineligibleGameSystemValue === 'FreelyDroppable'">
          <p>This game is ineligible in this league. {{ ineligiblePointsText }}</p>
          <p>Per your league settings, this game can be dropped <strong>for free</strong>, without using any of your drops.</p>
        </template>
        <template v-else-if="gameSlot.ineligibleGameSystemValue === 'NotDroppable'">
          <p>This game is ineligible in this league. {{ ineligiblePointsText }}</p>
          <p>Per your league settings, this game <strong>cannot be dropped</strong>.</p>
        </template>
        <template v-else>
          <p>This game is currently ineligible based on your league rules. {{ ineligiblePointsText }}</p>
          <p>The intention is for the league to discuss what should happen. If you manually mark the game as eligible or change your league rules, this will disappear.</p>
          <p>You could also choose to remove the game. The manager can use "Remove Publisher Game" to do that.</p>
        </template>
        <p>Errors:</p>
        <ul>
          <li v-for="error in gameSlot.eligibilityErrors" :key="error">{{ error }}</li>
        </ul>
      </b-popover>
      <font-awesome-icon v-if="gameSlot?.counterPickedGameIsInvalid" v-b-popover.hover.focus="counterPickedGameIsInvalidText" color="white" size="lg" icon="exclamation-triangle" />
    </span>

    <span v-if="gameSlot?.leagueSlot.counterPick && !publisherGame && (modelLine?.showCounterPickWarning ?? true)" class="game-status">
      <template v-if="!supportedYear.finished">
        Warning!
        <b-popover title="Warning!" teleport-to="body">
          <template #target>
            <font-awesome-icon color="white" size="lg" icon="exclamation-triangle" />
          </template>
          <p>If you do not fill this slot by the end of the year, it will count as -15 points.</p>
          <p v-if="hasEarlyCounterPickDeadline">Additionally, after {{ formatLongDate(counterPickDeadline) }} you will only be able to counter pick a game with a confirmed release date.</p>
          <p>See the FAQ for a full explanation.</p>
        </b-popover>
      </template>
      <template v-else>
        <font-awesome-icon v-b-popover.hover.focus="emptyCounterPickFinalText" color="white" size="lg" icon="exclamation-triangle" />
      </template>
    </span>
  </span>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';

import type { PublisherGameViewModel, PublisherSlotViewModel, PublisherViewModel } from '@/api/clients';
import { formatLongDate } from '@/globalFunctions';
import { usePublisherStore } from '@/store/publisherStore';
import type { GameTableLeagueYear } from '@/types/gameTableLeagueYear';
import type { PopoverContent } from '@/types/vueTypes';
import type { ModelSlotLine } from '@/utilities/modelPublisher';
import { year2022FeatureSupported } from '@/utilities/supportedYear';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';

export default defineComponent({
  setup() {
    const counterPickedGameIsInvalidText: PopoverContent = {
      title: 'Counter Picked Game is Ineligible',
      body: 'This counter pick counts for 0 points because the game in question is not eligible in this league, or in the slot the other player currently has it in.'
    };

    const delayContentionText: PopoverContent = {
      title: 'Delay in Contention',
      body:
        'There are very credible reports that this game has been delayed and therefore will not release this year. The game is still counted as a "will release" ' +
        'game for drop purposes, but it cannot be counter picked, just like a "will not release" game cannot be counter picked.'
    };

    const needsOpenCriticPage: PopoverContent = {
      title: 'Needs OpenCritic Link',
      body: "This game has released, but is not linked to an OpenCritic page. If one exists, you can 'suggest a correction' and we'll get it fixed."
    };

    const needsMoreReviewsText: PopoverContent = {
      title: 'Needs more reviews',
      body: 'This game has released, and has an OpenCritic page, but there are not enough reviews yet.'
    };

    const manuallyScoredText: PopoverContent = { title: 'Manually Scored', body: 'This game was manually scored by the league manager.' };

    const willReleaseEarlyAccessOnlyText: PopoverContent = {
      title: 'Planned for Early Access',
      body:
        'This game is planned for early access, and will not see a full release this year. ' +
        'However, as your league uses "Only Needs Score" mode, you will still receive points if the game receives a score on OpenCritic this year.'
    };

    const emptyCounterPickFinalText: PopoverContent = {
      title: 'Woops!',
      body: 'Since this slot was not filled, it counts as -15 points.'
    };

    const droppedText: PopoverContent = {
      title: 'Dropped',
      body: "This game is no longer on this publisher's lineup."
    };

    return {
      droppedText,
      counterPickedGameIsInvalidText,
      delayContentionText,
      needsOpenCriticPage,
      needsMoreReviewsText,
      manuallyScoredText,
      willReleaseEarlyAccessOnlyText,
      emptyCounterPickFinalText
    };
  },
  components: {
    MasterGamePopover,
    SlotTypeBadge
  },
  props: {
    leagueYear: { type: Object as PropType<GameTableLeagueYear>, required: true },
    publisherGame: { type: Object as PropType<PublisherGameViewModel>, default: undefined },
    gameSlot: { type: [Object, null] as PropType<PublisherSlotViewModel | null>, required: true },
    modelLine: { type: Object as PropType<ModelSlotLine>, default: undefined }
  },
  computed: {
    ...mapState(usePublisherStore, ['moveMode', 'heldSlot']),
    supportedYear(): GameTableLeagueYear['supportedYear'] {
      return this.leagueYear.supportedYear;
    },
    counterPickDeadline(): string {
      return this.leagueYear.settings.counterPickDeadline;
    },
    hasSpecialSlots(): boolean {
      return this.leagueYear.settings.hasSpecialSlots;
    },
    counterPickSourcePublisher(): PublisherViewModel | null {
      if (!this.publisherGame?.counterPick || !this.publisherGame.masterGame || !this.leagueYear.publishers) {
        return null;
      }
      const masterGameID = this.publisherGame.masterGame.masterGameID;
      for (const publisher of this.leagueYear.publishers) {
        for (const slot of publisher.gameSlots) {
          if (!slot.leagueSlot.counterPick && slot.publisherGame?.masterGame?.masterGameID === masterGameID) {
            return publisher;
          }
        }
      }
      return null;
    },
    ineligiblePointsText() {
      if (!year2022FeatureSupported(this.supportedYear.year)) {
        return 'Until you take action, the points the game received will still count.';
      }
      return 'Until you take action, the points the game received will not count.';
    },
    hasEarlyCounterPickDeadline() {
      return this.counterPickDeadline !== `${this.supportedYear.year}-12-31`;
    },
    gameDropBlockedText() {
      if (!this.publisherGame) {
        throw new Error("A slot without a game can't be drop blocked, and yet here we are.");
      }
      return {
        title: 'Locked!',
        body: `This game was counter picked by ${this.publisherGame.counterPickedBy}, so it cannot be dropped.`
      };
    },
    counterPickedText() {
      if (!this.publisherGame) {
        throw new Error("A slot without a game can't be counter picked, and yet here we are.");
      }
      return {
        title: 'Counter Picked!',
        body: `This game was counter picked by ${this.publisherGame.counterPickedBy}!`
      };
    },
    unlinkedText() {
      let body = 'This is a "custom game" that has not been linked to a master game. The league manager can link it using "associate game" in the sidebar.';
      if (this.hasSpecialSlots) {
        body += ' Since there is no way for the site to know what kind of game this is, it can be moved into any slot.';
      }
      return {
        title: 'Not Linked to Master Game',
        body
      };
    },
    willNotReleaseText() {
      if (!this.publisherGame) {
        throw new Error("A slot without a game can't be will not release, and yet here we are.");
      }

      if (this.supportedYear.finished) {
        return {
          title: 'Did Not Release',
          body: 'This game did not release in the league year.'
        };
      }
      if (this.publisherGame.manualWillNotRelease) {
        return {
          title: 'Will Not Release (League Override)',
          body: 'This game has been marked as "Will Not Release" manually by the league manager.'
        };
      }
      return {
        title: 'Will Not Release',
        body: 'This game will not release this year.'
      };
    },
    counterPickSourceText() {
      if (!this.counterPickSourcePublisher) {
        throw new Error('Could not find the publisher who this game was counter picked from.');
      }
      return {
        title: 'Publisher With Game',
        body: `This game is in ${this.counterPickSourcePublisher.publisherName}'s roster.`
      };
    }
  },
  methods: {
    formatLongDate,
    holdGame() {
      if (!this.gameSlot) {
        throw new Error("A dropped game can't be moved.");
      }
      const publisherStore = usePublisherStore();
      publisherStore.holdGame(this.gameSlot);
    },
    placeGame() {
      if (!this.gameSlot) {
        throw new Error("A dropped game isn't in a slot to move into.");
      }
      const publisherStore = usePublisherStore();
      publisherStore.moveGame(this.gameSlot);
    }
  }
});
</script>

<style scoped>
.game-name-column {
  display: inline-flex;
  justify-content: space-between;
  width: 100%;
}

.game-name-side {
  display: inline-flex;
  justify-content: flex-start;
}

.game-status {
  font-style: italic;
  margin-left: auto;
}

/* A model publisher's placeholder names keep to one line, and a warning beside one moves below it when they don't fit. */
.model-game-name-column {
  flex-wrap: wrap;
  column-gap: 0.5rem;
}

.model-game-name {
  white-space: nowrap;
}

.dropped-badge {
  position: relative;
  margin-right: 8px;
  background-color: black;
}

.move-button {
  font-size: 12px;
  padding: 3px;
  height: 25px;
  border-radius: 4px;
  color: #ffffff;
}
</style>
