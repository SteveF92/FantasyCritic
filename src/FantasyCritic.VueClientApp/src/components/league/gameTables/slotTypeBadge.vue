<template>
  <span>
    <template v-if="!gameSlot.former && gameSlot.specialSlot">
      <masterGameTagBadge v-if="gameSlot.specialSlot.requiredTags.length === 1" :tag-name="gameSlot.specialSlot.requiredTags[0]" short class="slot-badge"></masterGameTagBadge>
      <b-popover v-else placement="top" title="Flex Slot" teleport-to="body">
        <template #target>
          <span class="badge tag-badge slot-badge mg-badge-text" :style="getMultiBadgeColor(gameSlot.specialSlot.requiredTags)" :class="{ 'no-background': hideBackground }">
            <span aria-hidden="true">FLX</span>
            <span class="visually-hidden">Flex Slot</span>
          </span>
        </template>
        <p>A game in this slot must have at least one of these tags:</p>
        <ul>
          <li v-for="tagName in gameSlot.specialSlot.requiredTags" :key="tagName">{{ getMatchingTag(tagName).readableName }}</li>
        </ul>
      </b-popover>
    </template>
    <span
      v-if="!gameSlot.former && !gameSlot.specialSlot && !gameSlot.leagueSlot.counterPick"
      v-b-popover.hover.focus.top="regularText"
      class="badge tag-badge regular-slot-badge slot-badge mg-badge-text">
      <span aria-hidden="true">REG</span>
      <span class="visually-hidden">{{ regularText.title }}</span>
    </span>
    <span v-if="gameSlot.former" v-b-popover.hover.focus.top="droppedText" class="badge tag-badge dropped-badge slot-badge mg-badge-text">
      <span aria-hidden="true">DRP</span>
      <span class="visually-hidden">{{ droppedText.title }}</span>
    </span>
    <span v-if="!gameSlot.specialSlot && gameSlot.leagueSlot.counterPick" v-b-popover.hover.focus.top="counterPickText" class="badge tag-badge counter-pick-badge slot-badge mg-badge-text">
      <span aria-hidden="true">CPK</span>
      <span class="visually-hidden">{{ counterPickText.title }}</span>
    </span>
  </span>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { PublisherSlotViewModel } from '@/api/clients';
import type { PopoverContent } from '@/types/vueTypes';
import { getMatchingTag, getMultiBadgeColor } from '@/utilities/masterGameTags';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';

export default defineComponent({
  setup() {
    const regularText: PopoverContent = {
      title: 'Regular Slot',
      body: 'This slot has no special requirements, so it follows the normal eligibility rules for the league.'
    };
    const counterPickText: PopoverContent = {
      title: 'Counter Pick',
      body: 'This slot is for counter picks, which are bets against a game. See the FAQ for more details.'
    };
    const droppedText: PopoverContent = {
      title: 'Dropped',
      body: "This game is no longer on this publisher's lineup."
    };

    return { regularText, counterPickText, droppedText, getMatchingTag, getMultiBadgeColor };
  },
  components: {
    MasterGameTagBadge
  },
  props: {
    gameSlot: { type: Object as PropType<PublisherSlotViewModel>, required: true },
    hideBackground: { type: Boolean }
  }
});
</script>

<style scoped>
.slot-badge {
  position: relative;
  margin-right: 8px;
}

.regular-slot-badge {
  background-color: #cccccc;
}

.counter-pick-badge {
  background-color: #aa1e1e;
}

.dropped-badge {
  background-color: black;
}

.no-background {
  background-color: transparent !important;
  background-image: none !important;
}
</style>
