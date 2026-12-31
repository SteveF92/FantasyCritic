<template>
  <div>
    <div class="form-heading">
      <div class="form-title">
        <h3>{{ title }}</h3>
        <span v-if="isNew" class="badge text-bg-info">NEW</span>
      </div>
      <template v-if="!copying">
        <template v-if="canMoveUp || canMoveDown">
          <b-button ref="moveUp" variant="secondary" size="sm" aria-label="Move Up" :disabled="!canMoveUp" @click="$emit('move', 'Up')">
            <font-awesome-icon icon="arrow-up" />
          </b-button>
          <b-button ref="moveDown" variant="secondary" size="sm" aria-label="Move Down" :disabled="!canMoveDown" @click="$emit('move', 'Down')">
            <font-awesome-icon icon="arrow-down" />
          </b-button>
        </template>
        <b-button ref="duplicate" variant="secondary" size="sm" :disabled="!canDuplicate" @click="$emit('duplicate')">Duplicate Slot</b-button>
        <b-button ref="remove" variant="outline-danger" size="sm" :disabled="!canRemove" @click="$emit('remove')">Remove Slot</b-button>
      </template>
    </div>
    <b-alert v-if="copying" variant="info" :model-value="true">Click on any slot to copy the settings below into that slot.</b-alert>
    <div class="options-heading">
      <h4>Slot Options</h4>
      <b-button v-if="!copying || copying === 'All'" size="sm" :variant="copying ? 'primary' : 'secondary'" @click="$emit('toggleCopying', 'All')">
        <template v-if="copying">Stop Copying</template>
        <template v-else>Copy All to...</template>
      </b-button>
    </div>
    <slotOptionGroup
      id="slotAppearanceOptions"
      label="Customize Slot Name and Appearance"
      name="Appearance"
      :open="openGroup === 'Appearance'"
      :copying="copying"
      :problem="customScoresProblem"
      @toggle="toggleGroup('Appearance')"
      @toggle-copying="$emit('toggleCopying', 'Appearance')">
      <template v-if="modelValue.slotShortName || modelValue.slotColor || shownName" #value>
        <span v-if="modelValue.slotShortName" class="badge tag-badge mg-badge-text" :style="getSlotBackground(displayedSlot)">{{ modelValue.slotShortName }}</span>
        <span v-else-if="modelValue.slotColor" class="color-swatch" :style="getSlotBackground(displayedSlot)"></span>
        <span v-if="shownName" class="shown-name">{{ shownName }}</span>
      </template>
      <div class="mb-3">
        <label for="slotName" class="form-label">Slot Name</label>
        <input id="slotName" :value="modelValue.slotName" type="text" class="form-control" :maxlength="maxSlotNameLength" @input="updateName" @change="trimName" />
      </div>
      <div class="mb-3">
        <label for="slotShortName" class="form-label">Short Name</label>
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
        <label for="slotDescription" class="form-label">Description</label>
        <textarea
          id="slotDescription"
          :value="modelValue.slotDescription"
          class="form-control"
          rows="3"
          :maxlength="maxSlotDescriptionLength"
          @input="updateDescription"
          @change="trimDescription"></textarea>
      </div>
      <div class="mb-3">
        <label for="slotColor" class="form-label">Color</label>
        <div class="color-input">
          <input id="slotColor" ref="slotColor" :value="shownColor" type="color" class="form-control form-control-color" @input="updateColor" />
          <b-button v-if="modelValue.slotColor" variant="warning" size="sm" @click="clearColor">Clear</b-button>
        </div>
      </div>
      <p class="field-hint">
        These options only control appearance. Many of the other options in this section cause icons to show up in a slot's badge, but if you set a Short Name, that will be the only thing we show.
        This is useful if you have a good name for a complex slot that your league has agreed on.
      </p>
      <b-alert v-if="!customScoresAreExplained(modelValue)" variant="danger" class="mt-3 mb-0" :model-value="true">
        Slots with custom scoring rules need to have a name, short name, and description, so your league can know what your house rules are.
      </b-alert>
    </slotOptionGroup>
    <slotOptionGroup
      id="slotTagOptions"
      label="Require or Ban Tags"
      name="Tags"
      :open="openGroup === 'Tags'"
      :copying="copying"
      :problem="tagProblem"
      @toggle="toggleGroup('Tags')"
      @toggle-copying="$emit('toggleCopying', 'Tags')">
      <template v-if="modelValue.requirements.requiredTags.length > 0 || modelValue.requirements.bannedTags.length > 0" #value>
        <masterGameTagBadge v-for="tagName in modelValue.requirements.requiredTags" :key="tagName" :tag-name="tagName" short no-popover></masterGameTagBadge>
        <template v-if="modelValue.requirements.bannedTags.length > 0">
          <font-awesome-icon icon="ban" />
          <span class="visually-hidden">Banned Tags</span>
          <masterGameTagBadge v-for="tagName in modelValue.requirements.bannedTags" :key="tagName" :tag-name="tagName" short no-popover></masterGameTagBadge>
        </template>
      </template>
      <div class="mb-3">
        <label for="slotRequiredTags" class="form-label">Required Tags</label>
        <masterGameTagSelector
          id="slotRequiredTags"
          :model-value="getMatchingTags(modelValue.requirements.requiredTags)"
          :excluded-tag-names="modelValue.requirements.bannedTags"
          @update:model-value="updateRequiredTags"></masterGameTagSelector>
        <p class="field-hint">
          If you choose more than one tag for a single slot, then a game only needs to have at least <em>one</em> of those tags, not all of them. You can use this to say "this game must be a remake or
          a remaster", for example.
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
        <p class="field-hint">If you choose to ban tags, then if a game has even one tag that you have banned, it is not allowed in this slot.</p>
        <b-alert v-if="requiredAndBannedTags.length > 0" variant="danger" class="mt-3 mb-0" :model-value="true">
          The following tags are both required and banned, which is not valid: {{ requiredAndBannedTags.map((tag) => tag.readableName).join(', ') }}
        </b-alert>
      </div>
    </slotOptionGroup>
    <slotOptionGroup
      v-if="drafts.length >= 2"
      label="Tie this Slot to a Draft"
      name="Draft"
      :open="openGroup === 'Draft'"
      :copying="copying"
      :problem="combinesDraftWithDates(modelValue) ? 'Invalid dates chosen' : undefined"
      @toggle="toggleGroup('Draft')"
      @toggle-copying="$emit('toggleCopying', 'Draft')">
      <template v-if="tiedDraft" #value>{{ tiedDraft.name }}</template>
      <p v-if="hasFillDates && !modelValue.opensStartingWithDraftNumber">This option cannot be used in combination with the "Opens On/Closes On" options.</p>
      <template v-else>
        <label for="slotDraft" class="form-label">Locked Until Draft</label>
        <b-form-select id="slotDraft" v-model="draftNumber">
          <option :value="null">None</option>
          <option v-for="draft in laterDrafts" :key="draft.draftNumber" :value="draft.draftNumber">{{ draft.name }}</option>
        </b-form-select>
        <p class="field-hint">
          This option lets you lock off a slot until a specific draft. The slot can then be used during that draft, or after it either via bidding, trades, or other drafts later down the line.
        </p>
        <b-alert v-if="combinesDraftWithDates(modelValue)" variant="danger" class="mt-3 mb-0" :model-value="true">A slot cannot be tied to a draft while also having opening/closing dates.</b-alert>
      </template>
    </slotOptionGroup>
    <slotOptionGroup
      v-if="showsOpenAndCloseDates"
      label="Require this slot to be filled at specific times in the year"
      name="FillDates"
      :open="openGroup === 'FillDates'"
      :copying="copying"
      :problem="hasFillDateProblem ? 'Invalid dates chosen' : undefined"
      @toggle="toggleGroup('FillDates')"
      @toggle-copying="$emit('toggleCopying', 'FillDates')">
      <template v-if="hasFillDates" #value>
        <span v-if="modelValue.canBeFilledStartingOnDate">Opens On: {{ formatDateLong(modelValue.canBeFilledStartingOnDate) }}</span>
        <span v-if="modelValue.cannotBeFilledStartingOnDate">Closes On: {{ formatDateLong(modelValue.cannotBeFilledStartingOnDate) }}</span>
      </template>
      <p v-if="modelValue.opensStartingWithDraftNumber && !hasFillDates">This slot is tied to a draft, so it cannot also use these options.</p>
      <template v-else>
        <div class="form-columns date-columns">
          <div>
            <label for="slotOpeningDate" class="form-label">Opens On</label>
            <dateInput id="slotOpeningDate" :model-value="modelValue.canBeFilledStartingOnDate" @update:model-value="setOpeningDate"></dateInput>
          </div>
          <div>
            <label for="slotClosingDate" class="form-label">Closes On</label>
            <dateInput id="slotClosingDate" :model-value="modelValue.cannotBeFilledStartingOnDate" @update:model-value="setClosingDate"></dateInput>
          </div>
        </div>
        <p class="field-hint">These options let you control what dates this slot can be filled during. You can use this to specify that a slot must be filled during Q4, for example.</p>
        <b-alert v-if="combinesDraftWithDates(modelValue)" variant="danger" class="mt-3 mb-0" :model-value="true">A slot cannot be tied to a draft while also having opening/closing dates.</b-alert>
        <b-alert v-if="!isOpenLongEnough(modelValue)" variant="danger" class="mt-3 mb-0" :model-value="true">A slot must be open for at least a week.</b-alert>
        <b-alert v-if="!hasNoDateAfterYear(modelValue, year)" variant="danger" class="mt-3 mb-0" :model-value="true">All dates must be before the end of {{ year }}.</b-alert>
        <b-alert v-if="opensBeforeSeason(modelValue, year)" variant="danger" class="mt-3 mb-0" :model-value="true">Opening dates must be within the {{ year }} season.</b-alert>
        <b-alert v-if="closesBeforeYear(modelValue, year)" variant="danger" class="mt-3 mb-0" :model-value="true">Closing date must be in {{ year }}.</b-alert>
        <b-alert v-for="problem in releaseDateProblems.filter(involvesFillDates)" :key="problem" variant="danger" class="mt-3 mb-0" :model-value="true">
          <releaseDateProblemText :problem="problem" :year="year"></releaseDateProblemText>
        </b-alert>
      </template>
    </slotOptionGroup>
    <slotOptionGroup
      label="Require games in this slot to be released at specific times in the year"
      name="ReleaseDates"
      :open="openGroup === 'ReleaseDates'"
      :copying="copying"
      :problem="releaseDateProblems.length > 0 ? 'Invalid dates chosen' : undefined"
      @toggle="toggleGroup('ReleaseDates')"
      @toggle-copying="$emit('toggleCopying', 'ReleaseDates')">
      <template v-if="hasReleaseDates(modelValue.requirements)" #value>
        <span v-if="modelValue.requirements.mustBeReleasedAfterOrOnDate">Minimum Release Date: {{ formatDateLong(modelValue.requirements.mustBeReleasedAfterOrOnDate) }}</span>
        <span v-if="modelValue.requirements.mustBeReleasedBeforeOrOnDate">Maximum Release Date: {{ formatDateLong(modelValue.requirements.mustBeReleasedBeforeOrOnDate) }}</span>
      </template>
      <div class="form-columns date-columns">
        <div>
          <label for="slotMinimumReleaseDate" class="form-label">Minimum Release Date</label>
          <dateInput id="slotMinimumReleaseDate" :model-value="modelValue.requirements.mustBeReleasedAfterOrOnDate" @update:model-value="setMinimumReleaseDate"></dateInput>
        </div>
        <div>
          <label for="slotMaximumReleaseDate" class="form-label">Maximum Release Date</label>
          <dateInput id="slotMaximumReleaseDate" :model-value="modelValue.requirements.mustBeReleasedBeforeOrOnDate" @update:model-value="setMaximumReleaseDate"></dateInput>
        </div>
      </div>
      <p v-if="showsOpenAndCloseDates" class="field-hint">
        These options are similar to the ones above, but instead of being about when the slot can be filled, they control when the game in the slot must be released. You can use this to specify that a
        slot must contain a game that releases in Q4, for example.
      </p>
      <p v-else class="field-hint">
        These options let you control what dates a game in this slot must be released during. You can use this to specify that a slot must contain a game that releases in Q4, for example.
      </p>
      <b-alert v-for="problem in releaseDateProblems" :key="problem" variant="danger" class="mt-3 mb-0" :model-value="true">
        <releaseDateProblemText :problem="problem" :year="year"></releaseDateProblemText>
      </b-alert>
    </slotOptionGroup>
    <slotOptionGroup
      label="Custom Scoring Logic"
      name="CustomScores"
      :open="openGroup === 'CustomScores'"
      :copying="copying"
      :problem="customScoresProblem"
      @toggle="toggleGroup('CustomScores')"
      @toggle-copying="$emit('toggleCopying', 'CustomScores')">
      <template v-if="modelValue.usesCustomScores" #value>Uses Custom Scores Only</template>
      <b-form-checkbox :model-value="modelValue.usesCustomScores" @update:model-value="(checked) => setUsesCustomScores(checked === true)">
        <span class="checkbox-label">Only use Custom Scores for this game</span>
        <p>
          With this enabled, a game in this slot will no longer be scored based on its OpenCritic score. Instead, it will only receive points manually assigned to it. This is useful for certain types
          of "house rule" slots. If you're going to use this option, you must also use "Customize Slot Name and Appearance" to define exactly what this slot means to your league.
        </p>
      </b-form-checkbox>
      <b-alert v-if="!customScoresAreExplained(modelValue)" variant="danger" class="mt-3 mb-0" :model-value="true">
        Slots with custom scoring rules need to have a name, short name, and description, so your league can know what your house rules are.
      </b-alert>
    </slotOptionGroup>
  </div>
</template>

<script lang="ts">
import { defineComponent, type ComponentPublicInstance, type PropType } from 'vue';

import type { LeagueSlotRequest, MasterGameTagViewModel } from '@/api/clients';
import { intersection } from '@/globalFunctions';
import type { CopiedOptions, DisplayedLeagueSlot, SlotDraft, SlotOptionGroupName } from '@/types/vueTypes';
import { formatDateLong } from '@/utilities/formatters';
import {
  closesBeforeYear,
  combinesDraftWithDates,
  customScoresAreExplained,
  getReleaseDateProblems,
  getSlotBackground,
  getSlotColor,
  hasNoDateAfterYear,
  hasReleaseDates,
  involvesFillDates,
  isOpenLongEnough,
  opensBeforeSeason,
  type ReleaseDateProblem,
  type SlotMoveDirection
} from '@/utilities/leagueSlots';
import { getMatchingTags } from '@/utilities/masterGameTags';
import DateInput from '@/components/generic/dateInput.vue';
import ReleaseDateProblemText from '@/components/leagueSettings/releaseDateProblemText.vue';
import SlotOptionGroup from '@/components/leagueSettings/slotOptionGroup.vue';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';
import MasterGameTagSelector from '@/components/shared/masterGameTagSelector.vue';

export default defineComponent({
  setup() {
    // The lengths of the database columns.
    const maxSlotNameLength = 50;
    const maxSlotShortNameLength = 6;
    // The server's limit, in LeagueOptions.Validate.
    const maxSlotDescriptionLength = 300;
    return { maxSlotNameLength, maxSlotShortNameLength, maxSlotDescriptionLength };
  },
  components: {
    DateInput,
    MasterGameTagBadge,
    MasterGameTagSelector,
    ReleaseDateProblemText,
    SlotOptionGroup
  },
  props: {
    modelValue: { type: Object as PropType<LeagueSlotRequest>, required: true },
    title: { type: String, required: true },
    year: { type: Number, required: true },
    counterPick: { type: Boolean },
    drafts: { type: Array as PropType<SlotDraft[]>, required: true },
    hideFillDates: { type: Boolean },
    canMoveUp: { type: Boolean },
    canMoveDown: { type: Boolean },
    canDuplicate: { type: Boolean },
    canRemove: { type: Boolean },
    isNew: { type: Boolean },
    openGroup: { type: String as PropType<SlotOptionGroupName>, default: undefined },
    // Set while the slots that are clicked are given these options of this one. The rest of the form makes room.
    copying: { type: String as PropType<CopiedOptions>, default: undefined }
  },
  emits: {
    move: (_direction: SlotMoveDirection) => true,
    duplicate: () => true,
    remove: () => true,
    toggleCopying: (_options: CopiedOptions) => true,
    'update:modelValue': (_value: LeagueSlotRequest) => true,
    'update:openGroup': (_value: SlotOptionGroupName | undefined) => true
  },
  computed: {
    // A color input can't be empty, so until a color is chosen it shows the one the slot already has.
    shownColor(): string {
      return getSlotColor(this.displayedSlot);
    },
    displayedSlot(): DisplayedLeagueSlot {
      return { ...this.modelValue, counterPick: this.counterPick };
    },
    shownName(): string | undefined {
      return this.modelValue.slotName ?? this.modelValue.slotDescription;
    },
    // Every slot is empty until the first draft, so waiting for that one would change nothing.
    laterDrafts(): SlotDraft[] {
      return this.drafts.slice(1);
    },
    tiedDraft(): SlotDraft | undefined {
      return this.drafts.find((draft) => draft.draftNumber === this.modelValue.opensStartingWithDraftNumber);
    },
    hasFillDates(): boolean {
      return !!(this.modelValue.canBeFilledStartingOnDate || this.modelValue.cannotBeFilledStartingOnDate);
    },
    releaseDateProblems(): ReleaseDateProblem[] {
      return getReleaseDateProblems(this.modelValue, this.year);
    },
    hasFillDateProblem(): boolean {
      const slot = this.modelValue;
      const outsideSeason = !hasNoDateAfterYear(slot, this.year) || opensBeforeSeason(slot, this.year) || closesBeforeYear(slot, this.year);
      return combinesDraftWithDates(slot) || !isOpenLongEnough(slot) || outsideSeason || this.releaseDateProblems.some(involvesFillDates);
    },
    tagProblem(): string | undefined {
      return this.requiredAndBannedTags.length > 0 ? 'The following tags are both required and banned, which is not valid' : undefined;
    },
    // Shown with the names too, since that is where it is solved.
    customScoresProblem(): string | undefined {
      return customScoresAreExplained(this.modelValue) ? undefined : 'Slots with custom scoring rules need to have a name, short name, and description';
    },
    draftNumber: {
      get(): number | null {
        return this.modelValue.opensStartingWithDraftNumber ?? null;
      },
      set(draftNumber: number | null): void {
        this.$emit('update:modelValue', { ...this.modelValue, opensStartingWithDraftNumber: draftNumber ?? undefined });
      }
    },
    // A date set before, such as before a league became One Shot, still shows, so it can be cleared.
    showsOpenAndCloseDates(): boolean {
      return !this.hideFillDates || this.hasFillDates;
    },
    // Neither selector offers the other's tags, but a slot may already have been saved this way.
    requiredAndBannedTags(): MasterGameTagViewModel[] {
      const { requiredTags, bannedTags } = this.modelValue.requirements;
      return getMatchingTags(intersection(requiredTags, bannedTags));
    }
  },
  methods: {
    closesBeforeYear,
    combinesDraftWithDates,
    customScoresAreExplained,
    formatDateLong,
    getMatchingTags,
    getSlotBackground,
    hasNoDateAfterYear,
    hasReleaseDates,
    involvesFillDates,
    isOpenLongEnough,
    opensBeforeSeason,
    // For the form that replaces this one when its slot moves. A disabled button can't have the focus.
    focusMoveButton(direction: SlotMoveDirection): void {
      const focusUp = direction === 'Up' ? this.canMoveUp : !this.canMoveDown;
      ((focusUp ? this.$refs.moveUp : this.$refs.moveDown) as ComponentPublicInstance).$el.focus({ preventScroll: true });
    },
    focusDuplicateButton(): void {
      if (!this.canDuplicate) {
        this.focusRemoveButton();
        return;
      }
      (this.$refs.duplicate as ComponentPublicInstance).$el.focus({ preventScroll: true });
    },
    focusRemoveButton(): void {
      (this.$refs.remove as ComponentPublicInstance).$el.focus({ preventScroll: true });
    },
    toggleGroup(group: SlotOptionGroupName): void {
      this.$emit('update:openGroup', this.openGroup === group ? undefined : group);
    },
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
    setOpeningDate(date: string | null): void {
      this.$emit('update:modelValue', { ...this.modelValue, canBeFilledStartingOnDate: date ?? undefined });
    },
    setClosingDate(date: string | null): void {
      this.$emit('update:modelValue', { ...this.modelValue, cannotBeFilledStartingOnDate: date ?? undefined });
    },
    setMinimumReleaseDate(date: string | null): void {
      this.setRequirements({ mustBeReleasedAfterOrOnDate: date ?? undefined });
    },
    setMaximumReleaseDate(date: string | null): void {
      this.setRequirements({ mustBeReleasedBeforeOrOnDate: date ?? undefined });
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
.form-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
  margin-bottom: 0.5rem;
}

/* On a line of its own, so that the buttons stay in one place from slot to slot, however long the names are. */
.form-title {
  display: flex;
  flex: 0 0 100%;
  align-items: center;
  gap: 0.5rem;
}

.form-title h3 {
  margin-bottom: 0;
}

.options-heading h4 {
  flex: 1;
  margin-bottom: 0;
}

/* The first row of the option groups below, which have the border between them. */
.options-heading {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 0.75rem;
  border: 1px solid var(--bs-border-color);
  border-bottom: 0;
}

.color-swatch {
  width: 1.5rem;
  height: 1rem;
  border-radius: 4px;
}

.shown-name {
  flex: 1;
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.short-name-input {
  max-width: 8rem;
}

.color-input {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.date-columns {
  --form-column-min: 10rem;
  align-items: end;
  gap: 1rem;
}

.field-hint {
  margin: 0.5rem 0 0;
}
</style>
