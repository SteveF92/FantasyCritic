<template>
  <span>
    <span class="badge tag-badge mg-badge-text" :style="badgeColor">
      <span :id="targetID" class="tag-label" :tabindex="noPopover ? undefined : 0" :aria-describedby="popoverIsOpen ? popoverID : undefined">
        <template v-if="short">
          <span aria-hidden="true">{{ tag.shortName }}</span>
          <span class="visually-hidden">{{ tag.readableName }}</span>
        </template>
        <template v-else>{{ label ?? tag.readableName }}</template>
      </span>
      <button v-if="remove" type="button" class="tag-remove" :aria-label="`Remove ${tag.readableName}`" @click="remove">&times;</button>
    </span>
    <template v-if="!noPopover">
      <b-popover :id="popoverID" v-model="popoverIsOpen" :target="targetID" :placement="placement" lazy teleport-to="body" class="master-game-tag-popover">
        <template #title>
          {{ tag.readableName }}
        </template>
        {{ tag.description }}
        <div v-if="tag.examples && tag.examples.length > 0">
          <h6>Examples</h6>
          <ul>
            <li v-for="example in tag.examples" :key="example">{{ example }}</li>
          </ul>
        </div>
      </b-popover>
    </template>
  </span>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';
import type { PopoverPlacement } from 'bootstrap-vue-next';

import { MasterGameTagViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';

export default defineComponent({
  setup() {
    const id = useId();
    return { targetID: `tag-badge-${id}`, popoverID: `tag-popover-${id}` };
  },
  data() {
    return {
      popoverIsOpen: false
    };
  },
  props: {
    tagName: { type: String, required: true },
    short: { type: Boolean },
    //Shown in place of the tag's full name.
    label: { type: String },
    noPopover: { type: Boolean },
    placement: { type: String as PropType<PopoverPlacement>, default: 'right' },
    remove: { type: Function as PropType<() => void> }
  },
  computed: {
    tag(): MasterGameTagViewModel {
      const interLeagueStore = useInterLeagueStore();
      const tag = interLeagueStore.allTags.find((x) => x.name === this.tagName);
      if (!tag) {
        throw new Error(`Unknown master game tag: ${this.tagName}`);
      }
      return tag;
    },
    badgeColor(): { backgroundColor: string } {
      return {
        backgroundColor: '#' + this.tag.badgeColor
      };
    }
  }
});
</script>
<style scoped>
/* b-popover teleports the popover out of this component, so it doesn't get the scope. The z-index keeps a
   tag's popover above the master game popover the tag is shown in. */
:global(.master-game-tag-popover) {
  z-index: 300000;
}

/* Holds the hidden full name in, which would otherwise escape a scrolling table and lengthen the page. */
.tag-label {
  position: relative;
}

.tag-remove {
  margin-left: 0.5em;
  padding: 0;
  border: none;
  background: none;
  color: inherit;
  font: inherit;
  line-height: 1;
}
</style>
