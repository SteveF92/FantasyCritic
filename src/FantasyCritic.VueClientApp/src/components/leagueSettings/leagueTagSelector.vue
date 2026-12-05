<template>
  <div>
    <div class="reset-button-flex">
      <p class="drag-hint">
        <font-awesome-icon icon="bars" />
        Drag and Drop to Re-arrange, or use the "Allow" and "Ban" buttons.
      </p>
      <b-button variant="warning" class="reset-button" @click="resetValues">Reset Changes</b-button>
    </div>
    <b-alert v-if="showWarning && !showDanger && !showPortDanger" variant="warning" :model-value="true">You've chosen slightly non-standard settings. Be sure this is what you want.</b-alert>
    <b-alert v-if="showEarlyAccessWarning" variant="warning" :model-value="true">
      The settings you've chosen will allow an early access game to be drafted/bid on, but only
      <em>before</em>
      the game enters early access. This is a reasonable choice, but be careful - it's very rare for a game to go enter early access and then see a full release within the same year. For this reason,
      allowing early access games is more of a pitfall than anything else.
    </b-alert>
    <b-alert v-if="showEarlyAccessDanger" variant="warning" :model-value="true"
      >If you ban 'Planned for Early Access' you must also ban 'Currently in Early Access'. See the FAQ page for an explanation.</b-alert
    >
    <b-alert v-if="showDanger && !showPortDanger" variant="danger" :model-value="true">
      The settings you have selected are REALLY not recommended, unless you really know what you are doing and want a highly custom league.
    </b-alert>
    <b-alert v-if="showPortDanger" variant="danger" :model-value="true">
      Please, please, don't allow the tag 'Port'. These games very very rarely get new OpenCritic pages. You're free to allow the tag, but please be aware that this is an "unsupported" feature.
    </b-alert>
    <div class="row g-2">
      <div class="col-12 col-md-6">
        <div class="tag-drag-list bg-secondary">
          <h3 id="bannedTagsHeading" class="tag-header">Banned Tags</h3>
          <VueDraggable v-model="banned" class="tag-drag-items" group="tags" :delay="touchDragDelay" :delay-on-touch-only="true" role="list" aria-labelledby="bannedTagsHeading">
            <div v-for="element in banned" :key="element" class="tag-drag-item" role="listitem">
              <font-awesome-icon icon="bars" />
              <masterGameTagBadge :tag-name="element"></masterGameTagBadge>
              <b-button size="sm" variant="secondary" class="ms-auto" @click="allowTag(element)">
                Allow
                <span class="visually-hidden">{{ readableName(element) }}</span>
              </b-button>
            </div>
          </VueDraggable>
        </div>
      </div>

      <div class="col-12 col-md-6">
        <div class="tag-drag-list bg-secondary">
          <h3 id="allowedTagsHeading" class="tag-header">Allowed Tags</h3>
          <VueDraggable v-model="allowed" class="tag-drag-items" group="tags" :delay="touchDragDelay" :delay-on-touch-only="true" role="list" aria-labelledby="allowedTagsHeading">
            <div v-for="element in allowed" :key="element" class="tag-drag-item" role="listitem">
              <font-awesome-icon icon="bars" />
              <masterGameTagBadge :tag-name="element"></masterGameTagBadge>
              <b-button size="sm" variant="secondary" class="ms-auto" @click="banTag(element)">
                Ban
                <span class="visually-hidden">{{ readableName(element) }}</span>
              </b-button>
            </div>
          </VueDraggable>
        </div>
      </div>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { VueDraggable } from 'vue-draggable-plus';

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

const touchDragDelay = 300;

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
    VueDraggable,
    MasterGameTagBadge
  },
  props: {
    modelValue: { type: Object as PropType<LeagueTagOptionsViewModel>, required: true }
  },
  emits: {
    'update:modelValue': (_value: LeagueTagOptionsViewModel) => true
  },
  setup() {
    return { touchDragDelay };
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
    allowed: {
      get(): string[] {
        return selectableTagNames().filter((x) => !this.banned.includes(x));
      },
      set(_allowedValues: string[]) {
        //There's actually nothing for us to do here, because we don't send allowed values to the server.
      }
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
    banTag(tagName: string): void {
      this.banned = [...this.banned, tagName];
    },
    allowTag(tagName: string): void {
      this.banned = this.banned.filter((x) => x !== tagName);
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
  justify-content: space-between;
  margin-bottom: 10px;
}

.drag-hint {
  margin: 0;
  align-self: center;
  font-weight: bold;
}

.tag-drag-list {
  border-radius: 10px;
  padding: 5px;
}
.tag-drag-items {
  min-height: 40px;
}
.tag-drag-item {
  margin: 10px;
  position: relative;
  display: flex;
  align-items: center;
  gap: 0.5rem;
  padding: 4px 15px;
  margin-bottom: -1px;
  background-color: #5b6977 !important;
  border: 1px solid #ddd;
}
.tag-drag-item :deep(.badge) {
  white-space: normal;
  text-align: start;
}
.tag-drag-item .btn {
  flex-shrink: 0;
}
.tag-header {
  margin: 0;
  padding-left: 10px;
  font-size: 20px;
  font-weight: bold;
  line-height: inherit;
  color: var(--bs-primary);
}
</style>
