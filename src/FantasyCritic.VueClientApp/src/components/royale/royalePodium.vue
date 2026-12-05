<template>
  <section class="royale-podium">
    <div class="podium-header">
      <template v-if="podium.isPreviousQuarter">
        <h2>Last Quarter's Champions</h2>
        <div class="podium-subtitle">
          <router-link :to="{ name: 'criticsRoyale', params: { year: podium.year, quarter: podium.quarter } }">{{ podium.year }}-Q{{ podium.quarter }}</router-link>
        </div>
      </template>
      <h2 v-else>{{ podium.year }}-Q{{ podium.quarter }} Champions</h2>
    </div>

    <ol class="podium-stand" role="list">
      <li v-for="place in places" :key="place.ranking" class="podium-place" :class="`place-${place.ranking}`">
        <div class="podium-medal">{{ medals[place.ranking] }}</div>
        <div v-for="entry in place.entries" :key="entry.publisherID" class="podium-entry">
          <div class="podium-publisher">
            <span v-if="entry.publisherIcon && iconIsValid(entry.publisherIcon)" class="podium-publisher-icon">{{ entry.publisherIcon }}</span>
            <router-link :to="{ name: 'royalePublisher', params: { publisherid: entry.publisherID } }">{{ entry.publisherName }}</router-link>
          </div>
          <div class="podium-player">
            <router-link :to="{ name: 'royaleHistory', params: { userid: entry.userID } }">{{ entry.playerName }}</router-link>
          </div>
          <div class="podium-points">{{ formatScore(entry.totalFantasyPoints, 2) }} points</div>
        </div>
        <div class="podium-step" aria-hidden="true">{{ place.ranking }}</div>
      </li>
    </ol>
  </section>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';

import type { RoyalePodiumEntryViewModel, RoyalePodiumViewModel } from '@/api/clients';
import { publisherIconIsValid } from '@/globalFunctions';
import { formatScore } from '@/utilities/formatters';

interface PodiumPlace {
  ranking: number;
  entries: RoyalePodiumEntryViewModel[];
}

export default defineComponent({
  setup() {
    const medals: Record<number, string> = { 1: '🥇', 2: '🥈', 3: '🥉' };

    return { medals };
  },
  props: {
    podium: { type: Object as PropType<RoyalePodiumViewModel>, required: true }
  },
  computed: {
    places(): PodiumPlace[] {
      return [1, 2, 3]
        .map((ranking) => ({
          ranking,
          entries: this.podium.entries.filter((x) => x.ranking === ranking)
        }))
        .filter((x) => x.entries.length > 0);
    }
  },
  methods: {
    formatScore,
    iconIsValid(publisherIcon: string): boolean {
      return publisherIconIsValid(publisherIcon);
    }
  }
});
</script>

<style scoped>
.royale-podium {
  background: #252525;
  border: 2px solid rgba(var(--bs-primary-rgb), 0.35);
  border-radius: 8px;
  padding: 8px 10px 0;
  margin-bottom: 10px;
}

.podium-header {
  text-align: center;
  margin-bottom: 4px;
}

.podium-header h2 {
  font-size: 22px;
  margin-bottom: 0;
}

.podium-subtitle {
  font-size: 13px;
}

/* In ranking order, so a screen reader reads first place first; second stands on the left. */
.podium-stand {
  margin: 0;
  padding: 0;
  list-style: none;
  display: flex;
  justify-content: center;
  align-items: flex-end;
  gap: 6px;
}

.podium-place {
  flex: 0 1 200px;
  min-width: 0;
  display: flex;
  flex-direction: column;
  align-items: stretch;
  text-align: center;
}

.podium-medal {
  font-size: 26px;
  line-height: 1.1;
}

.place-2 {
  order: -1;
}

.place-1 .podium-medal {
  font-size: 34px;
}

.podium-entry {
  margin-bottom: 4px;
  padding: 0 4px;
  line-height: 1.25;
  overflow-wrap: anywhere;
}

.podium-publisher {
  font-weight: bold;
  font-size: 14px;
}

.place-1 .podium-publisher {
  font-size: 16px;
}

.podium-publisher-icon {
  margin-right: 4px;
}

.podium-player {
  font-size: 13px;
}

.podium-points {
  font-size: 12px;
}

.podium-step {
  border-radius: 6px 6px 0 0;
  color: rgba(0, 0, 0, 0.55);
  font-size: 22px;
  font-weight: bold;
  display: flex;
  align-items: center;
  justify-content: center;
}

.place-1 .podium-step {
  height: 60px;
  background: var(--bs-primary);
}

.place-2 .podium-step {
  height: 42px;
  background: #b4bac1;
}

.place-3 .podium-step {
  height: 30px;
  background: #b8733e;
}

@media only screen and (max-width: 576px) {
  .podium-publisher,
  .place-1 .podium-publisher {
    font-size: 13px;
  }

  .podium-player,
  .podium-points {
    font-size: 11px;
  }
}
</style>
