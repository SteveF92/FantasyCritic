<template>
  <div>
    <div class="reset-button-flex">
      <b-button variant="warning" class="reset-button" @click="resetValues">Reset Changes</b-button>
    </div>
    <div class="tag-groups">
      <div v-for="(group, index) in tagGroups" :key="group.label" class="tag-group" role="group" :aria-labelledby="`${idPrefix}-group-${index}`">
        <div class="tag-group-heading">
          <span :id="`${idPrefix}-group-${index}`" class="tag-group-label">{{ group.label }}</span>
          <font-awesome-icon v-if="group.helpText" v-b-popover.hover.focus="group.helpText" color="white" icon="info-circle" />
        </div>
        <ul class="tag-choices">
          <li v-for="tagName in group.tagNames" :key="tagName" class="tag-choice" :class="{ banned: isBanned(tagName) }">
            <input type="checkbox" class="form-check-input" :checked="!isBanned(tagName)" :aria-label="`Allow ${readableName(tagName)}`" @change="toggleTag(tagName)" />
            <masterGameTagBadge :tag-name="tagName" placement="top"></masterGameTagBadge>
          </li>
        </ul>
      </div>
    </div>
    <b-alert v-if="showWarning && !showDanger && !showPortDanger" variant="warning" :model-value="true">You've chosen slightly non-standard settings. Be sure this is what you want.</b-alert>
    <b-alert v-if="showEarlyAccessWarning" variant="warning" :model-value="true">
      The settings you've chosen will allow an early access game to be drafted/bid on, but only
      <em>before</em>
      the game enters early access. This is a reasonable choice, but be careful - it's very rare for a game to go enter early access and then see a full release within the same year. For this reason,
      allowing early access games is more of a pitfall than anything else.
    </b-alert>
    <b-alert v-if="showEarlyAccessDanger" variant="warning" :model-value="true"
      >If you ban 'Planned for Early Access' you must also ban 'Currently in Early Access'. There is not much sense in letting someone bid for a game, but only <em>after</em> they have a chance to
      play it.</b-alert
    >
    <b-alert v-if="showDanger && !showPortDanger" variant="danger" :model-value="true">
      The settings you have selected are REALLY not recommended, unless you really know what you are doing and want a highly custom league.
    </b-alert>
    <b-alert v-if="showPortDanger" variant="danger" :model-value="true">
      Please, please, don't allow the tag 'Port'. These games very very rarely get new OpenCritic pages. You're free to allow the tag, but please be aware that this is an "unsupported" feature.
    </b-alert>
  </div>
</template>

<script lang="ts">
import { defineComponent, useId, type PropType } from 'vue';

import type { LeagueTagOptionsViewModel } from '@/api/clients';
import { intersection } from '@/globalFunctions';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';

interface TagLists {
  banned: string[];
  allowed: string[];
}

interface LeagueTagSelectorData {
  initialValue: TagLists;
}

interface TagGroup {
  label: string;
  tagNames: string[];
  helpText?: string;
}

const tagGroupDefinitions: TagGroup[] = [
  { label: 'Standards', tagNames: ['NewGamingFranchise', 'NewGame'], helpText: `These are the core of any Fantasy Critic league, you really shouldn't ban these.` },
  {
    label: 'Re-Somethings',
    tagNames: ['Reimagining', 'Remake', 'PartialRemake', 'DirectorsCut', 'Remaster', 'Port'],
    helpText: `These tags are listed in order of "how much of a remake" they represent. Partial Remake and Director's Cut don't fall into a clean line, but the rest are in order.`
  },
  { label: 'Iterations', tagNames: ['ExpansionPack', 'YearlyInstallment'], helpText: `These games are sometimes considered too predictable to be interesting.` },
  {
    label: 'Early Access',
    tagNames: ['PlannedForEarlyAccess', 'CurrentlyInEarlyAccess'],
    helpText: `Early Access games are generally not a good fit for Fantasy Critic, period. Early Access games don't get OpenCritic scores, and it's very rare for a game to both enter and leave Early Access within a single year.`
  },
  {
    label: 'International Releases',
    tagNames: ['WillReleaseInternationallyFirst', 'ReleasedInternationally'],
    helpText: `If a game is already released in another region (e.g. Japan), players may be able to assess its quality early.`
  },
  {
    label: 'Quirky',
    tagNames: ['FreeToPlay', 'VirtualReality', 'UnannouncedGame'],
    helpText: `These tags don't fit in any of the other categories. For different reasons, these games can be pretty high risk.`
  }
];

function groupTagNames(selectable: string[]): TagGroup[] {
  const groups = tagGroupDefinitions.map((group) => ({ ...group, tagNames: group.tagNames.filter((x) => selectable.includes(x)) })).filter((group) => group.tagNames.length > 0);
  const grouped = tagGroupDefinitions.flatMap((group) => group.tagNames);
  const ungrouped = selectable.filter((x) => !grouped.includes(x));
  return ungrouped.length > 0 ? [...groups, { label: 'Other', tagNames: ungrouped }] : groups;
}

function selectableTagNames(): string[] {
  return useInterLeagueStore()
    .allTags.filter((x) => !x.systemTagOnly)
    .map((x) => x.name);
}

function initializeTagLists(tagLists: LeagueTagOptionsViewModel): TagLists {
  const tagNames = selectableTagNames();

  return {
    banned: tagNames.filter((x) => tagLists.banned.includes(x)),
    allowed: tagNames.filter((x) => !tagLists.banned.includes(x))
  };
}

function computeModelValue<K extends keyof LeagueTagOptionsViewModel>(key: K) {
  return {
    get(this: { modelValue: LeagueTagOptionsViewModel }): LeagueTagOptionsViewModel[K] {
      return this.modelValue[key];
    },
    set(this: { updateModelValue(changes: Partial<LeagueTagOptionsViewModel>): void }, value: LeagueTagOptionsViewModel[K]): void {
      const changes: Partial<LeagueTagOptionsViewModel> = {};
      changes[key] = value;
      this.updateModelValue(changes);
    }
  };
}

export default defineComponent({
  components: {
    MasterGameTagBadge
  },
  props: {
    modelValue: { type: Object as PropType<LeagueTagOptionsViewModel>, required: true }
  },
  emits: {
    'update:modelValue': (_value: LeagueTagOptionsViewModel) => true
  },
  setup() {
    return { idPrefix: `tag-selector-${useId()}` };
  },
  data(): LeagueTagSelectorData {
    const initialValue = initializeTagLists(this.modelValue);
    return {
      initialValue
    };
  },
  computed: {
    banned: computeModelValue('banned'),
    //required is not used for the time being, but the code is clearer with this here
    required: computeModelValue('required'),
    tagNames(): string[] {
      return selectableTagNames();
    },
    tagGroups(): TagGroup[] {
      return groupTagNames(this.tagNames);
    },
    allowed(): string[] {
      return this.tagNames.filter((x) => !this.banned.includes(x));
    },
    showWarning(): boolean {
      let recommendedAllowedTags = ['Reimagining'];
      let recommendedBannedTags = ['DirectorsCut', 'ReleasedInternationally', 'CurrentlyInEarlyAccess'];
      let bannedIntersection = intersection(this.banned, recommendedAllowedTags);
      let allowedIntersection = intersection(this.allowed, recommendedBannedTags);
      return bannedIntersection.length > 0 || allowedIntersection.length > 0;
    },
    showDanger(): boolean {
      let recommendedAllowedTags = ['NewGame', 'NewGamingFranchise', 'WillReleaseInternationallyFirst'];
      let recommendedBannedTags = ['Port'];
      let bannedIntersection = intersection(this.banned, recommendedAllowedTags);
      let allowedIntersection = intersection(this.allowed, recommendedBannedTags);
      return bannedIntersection.length > 0 || allowedIntersection.length > 0;
    },
    showPortDanger(): boolean {
      let recommendedAllowedTags: string[] = [];
      let recommendedBannedTags = ['Port'];
      let bannedIntersection = intersection(this.banned, recommendedAllowedTags);
      let allowedIntersection = intersection(this.allowed, recommendedBannedTags);
      return bannedIntersection.length > 0 || allowedIntersection.length > 0;
    },
    showEarlyAccessWarning(): boolean {
      return this.allowed.includes('PlannedForEarlyAccess') && !this.allowed.includes('CurrentlyInEarlyAccess');
    },
    showEarlyAccessDanger(): boolean {
      return this.allowed.includes('CurrentlyInEarlyAccess') && !this.allowed.includes('PlannedForEarlyAccess');
    }
  },
  methods: {
    updateModelValue(changes: Partial<LeagueTagOptionsViewModel>): void {
      this.$emit('update:modelValue', { ...this.modelValue, ...changes });
    },
    resetValues(): void {
      this.$emit('update:modelValue', { banned: this.initialValue.banned, required: [] });
    },
    isBanned(tagName: string): boolean {
      return this.banned.includes(tagName);
    },
    toggleTag(tagName: string): void {
      this.banned = this.isBanned(tagName) ? this.banned.filter((x) => x !== tagName) : [...this.banned, tagName];
    },
    readableName(tagName: string): string {
      return useInterLeagueStore().allTags.find((x) => x.name === tagName)?.readableName ?? tagName;
    }
  }
});
</script>

<style scoped>
.reset-button-flex {
  display: flex;
  justify-content: end;
  margin-bottom: 10px;
}

.tag-groups {
  display: grid;
  grid-template-columns: max-content minmax(0, 1fr);
  column-gap: 1.5rem;
  margin-bottom: 1rem;
}

.tag-group {
  display: grid;
  grid-column: 1 / -1;
  grid-template-columns: subgrid;
  align-items: center;
  row-gap: 0.5rem;
  padding: 0.5rem 0;
  border-top: 1px solid var(--bs-border-color);
}

.tag-group:last-child {
  border-bottom: 1px solid var(--bs-border-color);
}

.tag-group-heading {
  display: flex;
  align-items: center;
  gap: 0.375rem;
}

.tag-group-label {
  font-weight: bold;
  white-space: nowrap;
}

@media (max-width: 575.98px) {
  .tag-groups {
    grid-template-columns: minmax(0, 1fr);
  }
}

.tag-choices {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem 1.25rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

.tag-choice {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.tag-choice .form-check-input {
  flex-shrink: 0;
  width: 1.5rem;
  height: 1.5rem;
  margin: 0;
}

.tag-choice.banned :deep(.badge) {
  opacity: 0.5;
}
</style>
