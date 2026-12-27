<template>
  <div>
    <h3>{{ title }}</h3>
    <div class="mb-3">
      <label for="slotName" class="form-label">Slot Name (Optional)</label>
      <input id="slotName" :value="modelValue.slotName" type="text" class="form-control" :maxlength="maxSlotNameLength" @input="updateName" @change="trimName" />
    </div>
    <div class="mb-3">
      <label for="slotShortName" class="form-label">Short Name (Optional)</label>
      <input
        id="slotShortName"
        :value="modelValue.slotShortName"
        type="text"
        class="form-control short-name-input"
        :maxlength="maxSlotShortNameLength"
        autocapitalize="characters"
        autocomplete="off"
        spellcheck="false"
        @input="updateShortName"
        @change="trimShortName" />
    </div>
    <div class="mb-3">
      <label for="slotDescription" class="form-label">Description (Optional)</label>
      <textarea id="slotDescription" :value="modelValue.slotDescription" class="form-control" rows="3" @input="updateDescription" @change="trimDescription"></textarea>
    </div>
    <div class="mb-3">
      <label for="slotColor" class="form-label">Color (Optional)</label>
      <div class="color-input">
        <input id="slotColor" ref="slotColor" :value="shownColor" type="color" class="form-control form-control-color" @input="updateColor" />
        <b-button v-if="modelValue.slotColor" variant="warning" size="sm" @click="clearColor">Clear</b-button>
      </div>
    </div>
    <div class="mb-3">
      <b-form-checkbox :model-value="modelValue.usesCustomScores" @update:model-value="(checked) => setUsesCustomScores(checked === true)">
        <span class="checkbox-label">Uses Custom Scores Only</span>
        <p>
          If you check this, a game in this slot will no longer be scored based on its OpenCritic score. Instead, it will only receive points manually assigned to it. This is useful for certain types
          of "house rule" slots.
        </p>
      </b-form-checkbox>
    </div>
    <div class="mb-3">
      <label for="slotRequiredTags" class="form-label">Required Tags</label>
      <masterGameTagSelector
        id="slotRequiredTags"
        :model-value="getMatchingTags(modelValue.requirements.requiredTags)"
        :excluded-tag-names="modelValue.requirements.bannedTags"
        @update:model-value="updateRequiredTags"></masterGameTagSelector>
      <p class="tags-hint">
        If you choose more than one tag for a single slot, then a game only needs to have at least <em>one</em> of those tags, not all of them. You can use this to say "this game must be a remake or a
        remaster", for example.
      </p>
      <b-alert v-if="modelValue.requirements.requiredTags.includes('Port')" variant="danger" class="mt-3 mb-0" :model-value="true">
        Please, please, don't allow the tag 'Port'. These games very very rarely get new OpenCritic pages, so we usually end up assigning the points from the original game. You're free to allow the
        tag, but please be aware that this is an "unsupported" feature.
      </b-alert>
    </div>
    <div>
      <label for="slotBannedTags" class="form-label">Banned Tags</label>
      <masterGameTagSelector
        id="slotBannedTags"
        :model-value="getMatchingTags(modelValue.requirements.bannedTags)"
        :excluded-tag-names="modelValue.requirements.requiredTags"
        @update:model-value="updateBannedTags"></masterGameTagSelector>
      <p class="tags-hint">If you choose to ban tags, then if a game has even one tag that you have banned, it is not allowed in this slot.</p>
      <b-alert v-if="requiredAndBannedTags.length > 0" variant="danger" class="mt-3 mb-0" :model-value="true">
        The following tags are both required and banned, which is not valid: {{ requiredAndBannedTags.map((tag) => tag.readableName).join(', ') }}
      </b-alert>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { LeagueSlotRequest, MasterGameTagViewModel } from '@/api/clients';
import { intersection } from '@/globalFunctions';
import { getSlotColor } from '@/utilities/leagueSlots';
import { getMatchingTags } from '@/utilities/masterGameTags';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';

export default defineComponent({
  setup() {
    // The lengths of the database columns.
    const maxSlotNameLength = 50;
    const maxSlotShortNameLength = 6;
    return { maxSlotNameLength, maxSlotShortNameLength };
  },
  components: {
    MasterGameTagSelector
  },
  props: {
    modelValue: { type: Object as PropType<LeagueSlotRequest>, required: true },
    title: { type: String, required: true },
    counterPick: { type: Boolean }
  },
  emits: {
    'update:modelValue': (_value: LeagueSlotRequest) => true
  },
  computed: {
    // A color input can't be empty, so until a color is chosen it shows the one the slot already has.
    shownColor(): string {
      return getSlotColor({ ...this.modelValue, counterPick: this.counterPick });
    },
    // Neither selector offers the other's tags, but a slot may already have been saved this way.
    requiredAndBannedTags(): MasterGameTagViewModel[] {
      const { requiredTags, bannedTags } = this.modelValue.requirements;
      return getMatchingTags(intersection(requiredTags, bannedTags));
    }
  },
  methods: {
    getMatchingTags,
    updateName(event: Event): void {
      this.setName((event.target as HTMLInputElement).value);
    },
    trimName(event: Event): void {
      this.setName((event.target as HTMLInputElement).value.trim());
    },
    setName(slotName: string): void {
      this.$emit('update:modelValue', { ...this.modelValue, slotName: slotName || undefined });
    },
    updateShortName(event: Event): void {
      const input = event.target as HTMLInputElement;
      // An upper case letter can be longer: ß becomes SS.
      const upperCase = input.value.toUpperCase().slice(0, this.maxSlotShortNameLength);
      if (input.value !== upperCase) {
        // Setting the value moves the cursor to the end.
        const { selectionStart, selectionEnd } = input;
        input.value = upperCase;
        input.setSelectionRange(selectionStart, selectionEnd);
      }
      this.setShortName(upperCase);
    },
    trimShortName(event: Event): void {
      this.setShortName((event.target as HTMLInputElement).value.trim());
    },
    setShortName(slotShortName: string): void {
      this.$emit('update:modelValue', { ...this.modelValue, slotShortName: slotShortName || undefined });
    },
    updateDescription(event: Event): void {
      this.setDescription((event.target as HTMLTextAreaElement).value);
    },
    trimDescription(event: Event): void {
      this.setDescription((event.target as HTMLTextAreaElement).value.trim());
    },
    setDescription(slotDescription: string): void {
      this.$emit('update:modelValue', { ...this.modelValue, slotDescription: slotDescription || undefined });
    },
    updateColor(event: Event): void {
      this.setColor((event.target as HTMLInputElement).value.slice(1));
    },
    clearColor(): void {
      this.setColor(undefined);
      // The button that had the focus is about to go.
      (this.$refs.slotColor as HTMLElement).focus();
    },
    setColor(slotColor: string | undefined): void {
      this.$emit('update:modelValue', { ...this.modelValue, slotColor });
    },
    setUsesCustomScores(usesCustomScores: boolean): void {
      this.$emit('update:modelValue', { ...this.modelValue, usesCustomScores });
    },
    updateRequiredTags(tags: MasterGameTagViewModel[]): void {
      this.setRequirements({ requiredTags: tags.map((tag) => tag.name) });
    },
    updateBannedTags(tags: MasterGameTagViewModel[]): void {
      this.setRequirements({ bannedTags: tags.map((tag) => tag.name) });
    },
    setRequirements(changes: Partial<LeagueSlotRequest['requirements']>): void {
      this.$emit('update:modelValue', { ...this.modelValue, requirements: { ...this.modelValue.requirements, ...changes } });
    }
  }
});
</script>

<style scoped>
.short-name-input {
  max-width: 8rem;
}

.color-input {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.tags-hint {
  margin: 0.5rem 0 0;
}
</style>
