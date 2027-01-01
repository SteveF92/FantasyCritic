<template>
  <span>
    <b-popover placement="top" :title="title" lazy teleport-to="body">
      <template #target="{ id, active }">
        <component
          :is="isButton ? 'button' : 'span'"
          :type="isButton ? 'button' : undefined"
          :aria-pressed="pressed"
          class="badge tag-badge slot-badge mg-badge-text"
          :class="{ stretched }"
          :style="hideBackground ? undefined : getSlotBackground(leagueSlot)"
          :tabindex="isButton ? undefined : 0"
          :aria-describedby="active ? id : undefined">
          <span aria-hidden="true">{{ leagueSlot.slotShortName ?? kind.shortName }}</span>
          <span v-if="showsIcons" class="badge-icons">
            <font-awesome-icon v-if="bannedTags.length > 0" icon="ban" />
            <font-awesome-icon v-if="hasReleaseDates" icon="calendar-day" />
          </span>
          <span class="visually-hidden">{{ title }}</span>
        </component>
      </template>

      <p v-if="leagueSlot.slotDescription" class="preserve-whitespace">{{ leagueSlot.slotDescription }}</p>
      <p v-if="leagueSlot.usesCustomScores">This slot uses a custom scoring system, which is determined by your league.</p>
      <p v-if="leagueSlot.counterPick">This slot is for counter picks, which are bets against a game. See the FAQ for more details.</p>

      <p v-if="bannedTags.length === 1">This slot specifically bans games with the '{{ bannedTags[0].readableName }}' tag.</p>
      <p v-if="bannedTags.length > 1">This slot specifically bans games with any of the following tags: {{ bannedTags.map((tag) => `'${tag.readableName}'`).join(', ') }}.</p>

      <p v-if="minimumDate && maximumDate">A game in this slot must be released no earlier than {{ formatDateLong(minimumDate) }} and no later than {{ formatDateLong(maximumDate) }}.</p>
      <p v-else-if="minimumDate">A game in this slot must be released no earlier than {{ formatDateLong(minimumDate) }}.</p>
      <p v-else-if="maximumDate">A game in this slot must be released no later than {{ formatDateLong(maximumDate) }}.</p>

      <template v-if="singleTag">
        <p v-if="leagueSlot.slotDescription || leagueSlot.usesCustomScores || leagueSlot.counterPick || bannedTags.length > 0 || hasReleaseDates" class="tag-heading">
          <strong>{{ singleTag.readableName }}</strong>
        </p>
        <p>{{ singleTag.description }}</p>
        <template v-if="singleTag.examples.length > 0">
          <h6>Examples</h6>
          <ul>
            <li v-for="example in singleTag.examples" :key="example">{{ example }}</li>
          </ul>
        </template>
      </template>
      <template v-else-if="requiredTags.length > 1">
        <p>A game in this slot must have at least one of these tags:</p>
        <ul>
          <li v-for="tag in requiredTags" :key="tag.name">{{ tag.readableName }}</li>
        </ul>
      </template>
      <p v-else-if="!leagueSlot.counterPick && !leagueSlot.slotDescription && bannedTags.length === 0 && !hasReleaseDates">
        This slot has no special requirements, so it follows the normal eligibility rules for the league.
      </p>
    </b-popover>
  </span>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { MasterGameTagViewModel } from '@/api/clients';
import type { DisplayedLeagueSlot } from '@/types/vueTypes';
import { formatDateLong } from '@/utilities/formatters';
import { getSlotBackground, hasReleaseDates } from '@/utilities/leagueSlots';
import { getMatchingTag } from '@/utilities/masterGameTags';

interface SlotKind {
  name: string;
  shortName: string;
}

export default defineComponent({
  props: {
    leagueSlot: { type: Object as PropType<DisplayedLeagueSlot>, required: true },
    hideBackground: { type: Boolean },
    // For a badge in a table column of its own, so that they are all as wide as the widest.
    stretched: { type: Boolean },
    // Makes the badge a button that is pressed or not.
    pressed: { type: Boolean, default: undefined }
  },
  computed: {
    isButton(): boolean {
      return this.pressed !== undefined;
    },
    requiredTags(): MasterGameTagViewModel[] {
      return this.leagueSlot.requirements.requiredTags.map((tagName) => getMatchingTag(tagName));
    },
    bannedTags(): MasterGameTagViewModel[] {
      return this.leagueSlot.requirements.bannedTags.map((tagName) => getMatchingTag(tagName));
    },
    singleTag(): MasterGameTagViewModel | undefined {
      return this.requiredTags.length === 1 ? this.requiredTags[0] : undefined;
    },
    singleBannedTag(): MasterGameTagViewModel | undefined {
      return this.bannedTags.length === 1 ? this.bannedTags[0] : undefined;
    },
    minimumDate(): string | undefined {
      return this.leagueSlot.requirements.mustBeReleasedAfterOrOnDate;
    },
    maximumDate(): string | undefined {
      return this.leagueSlot.requirements.mustBeReleasedBeforeOrOnDate;
    },
    hasReleaseDates(): boolean {
      return hasReleaseDates(this.leagueSlot.requirements);
    },
    // A league's own short name is trusted to say what the icons would.
    showsIcons(): boolean {
      return !this.leagueSlot.slotShortName && (this.bannedTags.length > 0 || this.hasReleaseDates);
    },
    kind(): SlotKind {
      if (this.leagueSlot.counterPick) {
        return { name: this.counterPickName, shortName: 'CPK' };
      }
      if (this.singleTag) {
        return { name: this.singleTag.readableName, shortName: this.singleTag.shortName };
      }
      if (this.requiredTags.length > 0) {
        return { name: 'Flex Slot', shortName: 'FLEX' };
      }
      if (this.singleBannedTag) {
        return { name: `No ${this.singleBannedTag.readableName}`, shortName: 'LTD' };
      }
      if (this.bannedTags.length > 0) {
        return { name: 'Tag Limited Slot', shortName: 'LTD' };
      }
      return this.hasReleaseDates ? { name: 'Release Date Restricted', shortName: 'TIMED' } : { name: 'Regular Slot', shortName: 'REG' };
    },
    counterPickName(): string {
      if (this.singleTag) {
        return `Counter Pick - ${this.singleTag.readableName}`;
      }
      if (this.requiredTags.length > 0) {
        return 'Counter Pick - Flex';
      }
      if (this.singleBannedTag) {
        return `Counter Pick - No ${this.singleBannedTag.readableName}`;
      }
      if (this.bannedTags.length > 0) {
        return 'Counter Pick - Tag Limited';
      }
      return this.hasReleaseDates ? 'Counter Pick - Release Date Restricted' : 'Counter Pick';
    },
    title(): string {
      const slotName = this.leagueSlot.slotName;
      if (!slotName) {
        return this.kind.name;
      }
      if (this.leagueSlot.counterPick) {
        return `Counter Pick - ${slotName}`;
      }
      const isAboutOneTag = this.singleTag || (this.requiredTags.length === 0 && this.singleBannedTag);
      return isAboutOneTag ? `${slotName} - ${this.kind.name}` : slotName;
    }
  },
  methods: {
    formatDateLong,
    getSlotBackground
  }
});
</script>

<style scoped>
.slot-badge {
  position: relative;
  margin-right: 8px;
}

button.slot-badge {
  border: 0;
}

.slot-badge.stretched {
  display: flex;
  justify-content: center;
  margin-right: 0;
}

/* Without the empty space that Font Awesome leaves on both sides of an icon. */
.badge-icons {
  --fa-width: auto;
}

.badge-icons :deep(svg) {
  margin-left: 4px;
}

/* The same black outline as the badge's text, which a text shadow can't give an icon. */
.badge-icons :deep(path) {
  stroke: black;
  stroke-width: 75px;
  paint-order: stroke;
}

.tag-heading {
  padding-top: 1rem;
  border-top: 1px solid var(--bs-white);
}
</style>
