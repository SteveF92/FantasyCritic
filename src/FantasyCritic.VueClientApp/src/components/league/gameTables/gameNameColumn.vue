<template>
  <span class="game-name-column" :class="{ 'wrapping-column': modelLine || emptySlotStatus?.draft }">
    <span class="game-name-side">
      <b-button v-if="gameCanMove" variant="danger" class="move-button outlined-text position-relative me-1" @click="holdGame">
        Move
        <span v-if="publisherGame" class="visually-hidden">{{ publisherGame.gameName }}</span>
      </b-button>
      <b-button v-if="heldGameCanMoveHere" variant="success" class="move-button outlined-text me-1" @click="placeGame">Here</b-button>
      <slotTypeBadge v-if="!hideBadge && gameSlot && (hasSpecialSlots || gameSlot.leagueSlot.counterPick)" :league-slot="gameSlot.leagueSlot"></slotTypeBadge>
      <b-popover v-if="!gameSlot" placement="top" title="Dropped" teleport-to="body">
        <template #target>
          <span class="badge tag-badge dropped-badge mg-badge-text">
            <span aria-hidden="true">DRP</span>
            <span class="visually-hidden">Dropped</span>
          </span>
        </template>
        This game is no longer on this publisher's lineup.
      </b-popover>
      <span v-if="emptySlotStatus" class="slot-status">
        <emptySlotIcon :status="emptySlotStatus" :counter-pick="gameSlot?.leagueSlot.counterPick"></emptySlotIcon>
      </span>
      <span v-if="modelLine || emptySlotStatus?.draft">
        <span v-if="modelLine" class="d-block">{{ modelLine.gameName }}</span>
        <span v-if="modelLine?.isForFirstDraft" class="badge text-bg-info">First Draft</span>
        <span v-if="emptySlotStatus?.draft" class="small text-body-secondary">(Unlocks in Draft {{ emptySlotStatus.draft.draftNumber }})</span>
      </span>
      <span v-if="publisherGame" class="master-game-popover">
        <masterGamePopover v-if="publisherGame.masterGame" :master-game="publisherGame.masterGame" :show-as-warning="gameSlot?.showWarningRow ?? false"></masterGamePopover>
        <span v-if="!publisherGame.masterGame">{{ publisherGame.gameName }}</span>
      </span>
    </span>

    <span v-if="publisherGame" class="game-info-side">
      <gameIconPopover v-if="!publisherGame.masterGame" icon="question-circle" title="Not Linked to Master Game">
        This is a "custom game" that has not been linked to a master game. The league manager can link it using "associate game" in the sidebar.
        <template v-if="hasSpecialSlots">Since there is no way for the site to know what kind of game this is, it can be moved into any slot.</template>
      </gameIconPopover>
      <template v-if="publisherGame.masterGame && !publisherGame.willRelease">
        <gameIconPopover v-if="supportedYear.finished" icon="calendar-times" title="Did Not Release">This game did not release in the league year.</gameIconPopover>
        <gameIconPopover v-else-if="publisherGame.manualWillNotRelease" icon="calendar-times" title="Will Not Release (League Override)">
          This game has been marked as "Will Not Release" manually by the league manager.
        </gameIconPopover>
        <gameIconPopover v-else icon="calendar-times" title="Will Not Release">This game will not release this year.</gameIconPopover>
      </template>
      <gameIconPopover v-if="publisherGame.masterGame && publisherGame.willReleaseEarlyAccessOnly" icon="calendar-days" title="Planned for Early Access">
        This game is planned for early access, and will not see a full release this year. However, as your league uses "Only Needs Score" mode, you will still receive points if the game receives a
        score on OpenCritic this year.
      </gameIconPopover>
      <gameIconPopover v-if="publisherGame.masterGame && publisherGame.masterGame.delayContention" icon="balance-scale" title="Delay in Contention">
        There are very credible reports that this game has been delayed and therefore will not release this year. The game is still counted as a "will release" game for drop purposes, but it cannot be
        counter picked, just like a "will not release" game cannot be counter picked.
      </gameIconPopover>
      <gameIconPopover v-if="publisherGame.counterPicked && !publisherGame.dropBlocked" icon="crosshairs" title="Counter Picked!">
        This game was counter picked by {{ publisherGame.counterPickedBy }}!
      </gameIconPopover>
      <gameIconPopover v-if="publisherGame.counterPick && counterPickSourcePublisher" icon="user" title="Publisher With Game">
        This game is in {{ counterPickSourcePublisher.publisherName }}'s roster.
      </gameIconPopover>
      <gameIconPopover v-if="publisherGame.dropBlocked" icon="lock" title="Locked!">This game was counter picked by {{ publisherGame.counterPickedBy }}, so it cannot be dropped.</gameIconPopover>
      <font-awesome-icon
        v-if="publisherGame.masterGame && publisherGame.masterGame.showNote && publisherGame.masterGame.notes"
        v-b-popover.hover.focus="publisherGame.masterGame.notes"
        color="white"
        size="lg"
        icon="flag" />
      <template v-if="publisherGame.released && publisherGame.masterGame && !supportedYear.finished && !publisherGame.criticScore">
        <gameIconPopover v-if="!publisherGame.masterGame.openCriticID" icon="link-slash" title="Needs OpenCritic Link">
          This game has released, but is not linked to an OpenCritic page. If one exists, you can 'suggest a correction' and we'll get it fixed.
        </gameIconPopover>
        <gameIconPopover v-else icon="hourglass-half" title="Needs more reviews"> This game has released, and has an OpenCritic page, but there are not enough reviews yet. </gameIconPopover>
      </template>

      <gameIconPopover v-if="publisherGame.manualCriticScore || hasManualBonus" icon="pen" title="Manually Scored">
        <p v-if="publisherGame.manualCriticScore">
          This game was manually scored with a critic score of {{ publisherGame.criticScore }} by the league manager.

          <template v-if="publisherGame.masterGame?.criticScore">The game itself has a critic score of {{ formatScore(publisherGame.masterGame.criticScore) }}.</template>
          <template v-else>The game itself has no critic score.</template>
        </p>

        <p v-if="hasManualBonus">This game was manually given {{ publisherGame.manualBonusFantasyPoints }} bonus points.</p>
      </gameIconPopover>
      <gameIconPopover v-if="gameSlot && !gameSlot.gameMeetsSlotCriteria && !gameSlot.gameIsCancelled" icon="exclamation-triangle" title="Ineligible Game">
        <p>
          <template v-if="gameSlot.gameEligibleInAnyLeagueSlot">This game is not eligible for this slot.</template>
          <template v-else-if="gameSlot.ineligibleGameSystemValue === 'CaseByCase'">This game is currently ineligible based on your league rules.</template>
          <template v-else>This game is ineligible in this league.</template>
          Until you take action, the points the game received will
          <template v-if="ineligiblePointsCount">still</template>
          <template v-else>not</template>
          count.
        </p>
        <template v-if="gameSlot.gameEligibleInAnyLeagueSlot">
          <p>You can either move this game to a different slot, or, if your league disagrees with the tags this game has, you can override the tags for this game.</p>
        </template>
        <template v-else-if="gameSlot.ineligibleGameSystemValue === 'DroppableAsWillNotRelease'">
          <p>Per your league settings, this game can be dropped using a <strong>Will Not Release</strong> drop.</p>
        </template>
        <template v-else-if="gameSlot.ineligibleGameSystemValue === 'FreelyDroppable'">
          <p>Per your league settings, this game can be dropped <strong>for free</strong>, without using any of your drops.</p>
        </template>
        <template v-else-if="gameSlot.ineligibleGameSystemValue === 'NotDroppable'">
          <p>Per your league settings, this game <strong>cannot be dropped</strong>.</p>
        </template>
        <template v-else>
          <p>The intention is for the league to discuss what should happen. If you manually mark the game as eligible or change your league rules, this will disappear.</p>
          <p>You could also choose to remove the game. The manager can use "Remove Publisher Game" to do that.</p>
        </template>
        <p>Errors:</p>
        <ul>
          <li v-for="error in gameSlot.eligibilityErrors" :key="error">{{ error }}</li>
        </ul>
      </gameIconPopover>
      <gameIconPopover v-if="gameSlot?.counterPickedGameIsInvalid" icon="exclamation-triangle" title="Counter Picked Game is Ineligible">
        This counter pick counts for 0 points because the game in question is not eligible in this league, or in the slot the other player currently has it in.
      </gameIconPopover>
    </span>

    <span v-if="gameSlot?.leagueSlot.counterPick && !publisherGame && (modelLine?.showCounterPickWarning ?? true)" class="game-status">
      <template v-if="!supportedYear.finished">
        Warning!
        <gameIconPopover icon="exclamation-triangle" title="Warning!">
          <template v-if="emptySlotStatus?.state === 'Closed'">
            <p v-if="emptySlotStatus.closingDate">This slot was not filled before its closing date of {{ formatLongDate(emptySlotStatus.closingDate) }}, so it counts as -15 points.</p>
            <p v-else>This slot was not filled by the end of the year, so it counts as -15 points.</p>
          </template>
          <p v-else-if="emptySlotStatus?.closingDate">If you do not fill this slot before {{ formatLongDate(emptySlotStatus.closingDate) }}, it will count as -15 points.</p>
          <p v-else>If you do not fill this slot by the end of the year, it will count as -15 points.</p>

          <p v-if="hasEarlyCounterPickDeadline && emptySlotStatus?.state !== 'Closed'">
            Additionally, after {{ formatLongDate(counterPickDeadline) }} you will only be able to counter pick a game with a confirmed release date.
          </p>
          <p>See the FAQ for a full explanation.</p>
        </gameIconPopover>
      </template>
      <gameIconPopover v-else icon="exclamation-triangle" title="Woops!">Since this slot was not filled, it counts as -15 points.</gameIconPopover>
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
import { formatScore } from '@/utilities/formatters';
import { getEmptySlotStatus, type EmptySlotStatus } from '@/utilities/leagueSlots';
import type { ModelSlotLine } from '@/utilities/modelPublisher';
import { year2022FeatureSupported } from '@/utilities/supportedYear';
import EmptySlotIcon from '@/components/league/gameTables/emptySlotIcon.vue';
import GameIconPopover from '@/components/league/gameTables/gameIconPopover.vue';
import SlotTypeBadge from '@/components/league/gameTables/slotTypeBadge.vue';
import MasterGamePopover from '@/components/shared/masterGamePopover.vue';

export default defineComponent({
  components: {
    EmptySlotIcon,
    GameIconPopover,
    MasterGamePopover,
    SlotTypeBadge
  },
  props: {
    leagueYear: { type: Object as PropType<GameTableLeagueYear>, required: true },
    publisherGame: { type: Object as PropType<PublisherGameViewModel>, default: undefined },
    gameSlot: { type: [Object, null] as PropType<PublisherSlotViewModel | null>, required: true },
    modelLine: { type: Object as PropType<ModelSlotLine>, default: undefined },
    hideBadge: { type: Boolean }
  },
  computed: {
    ...mapState(usePublisherStore, ['moveMode', 'heldSlot', 'counterPicksCanMove']),
    gameCanMove(): boolean {
      if (!this.moveMode || this.heldSlot || !this.publisherGame || !this.gameSlot) {
        return false;
      }
      return !this.gameSlot.leagueSlot.counterPick || this.counterPicksCanMove;
    },
    heldGameCanMoveHere(): boolean {
      return !!this.heldSlot && !!this.gameSlot && this.heldSlot.leagueSlot.counterPick === this.gameSlot.leagueSlot.counterPick;
    },
    supportedYear(): GameTableLeagueYear['supportedYear'] {
      return this.leagueYear.supportedYear;
    },
    counterPickDeadline(): string {
      return this.leagueYear.settings.counterPickDeadline;
    },
    hasManualBonus(): boolean {
      return typeof this.publisherGame?.manualBonusFantasyPoints === 'number';
    },
    hasSpecialSlots(): boolean {
      return this.leagueYear.settings.hasSpecialSlots;
    },
    emptySlotStatus(): EmptySlotStatus | undefined {
      return this.gameSlot ? getEmptySlotStatus(this.gameSlot, this.leagueYear.drafts) : undefined;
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
    ineligiblePointsCount(): boolean {
      return !year2022FeatureSupported(this.supportedYear.year);
    },
    hasEarlyCounterPickDeadline() {
      return this.counterPickDeadline !== `${this.supportedYear.year}-12-31`;
    }
  },
  methods: {
    formatLongDate,
    formatScore,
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

/* At least as tall as the slot's badge, so that the icon is level with it. */
.slot-status {
  display: inline-flex;
  align-items: center;
  min-height: 22px;
}

/* Some games have a single word that is wider than a phone's screen. */
.master-game-popover {
  overflow-wrap: anywhere;
}

.game-status {
  font-style: italic;
  margin-left: auto;
}

/* A warning that doesn't fit beside a placeholder name or the draft that a slot waits for moves below it. */
.wrapping-column {
  flex-wrap: wrap;
  column-gap: 0.5rem;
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
