<template>
  <div class="summary">
    <div v-if="!hideImage" class="game-image-area">
      <div v-if="ggLink && ggCoverArtLink" class="gg-image-area">
        <img :src="ggCoverArtLink" :alt="`${masterGame.gameName} cover art`" class="game-image" />
        <a :href="ggLink" target="_blank" class="image-credit">
          Image Provided by GG|
          <font-awesome-icon icon="external-link-alt" />
          <span class="visually-hidden">(opens in a new tab)</span>
        </a>
      </div>
      <font-awesome-layers v-if="!masterGame.ggCoverArtFileName" class="fa-8x no-game-image">
        <font-awesome-icon :icon="['far', 'square']" />
        <font-awesome-layers-text transform="shrink-14" value="No image found" />
      </font-awesome-layers>
    </div>

    <div class="game-description">
      <h4 class="game-name">{{ masterGame.gameName }}</h4>

      <dl class="details">
        <div v-if="masterGame.tags && masterGame.tags.length > 0" class="long-tag-list">
          <dt>Tags:</dt>
          <dd>
            <masterGameTagBadge v-for="tag in masterGame.tags" :key="tag" :tag-name="tag"></masterGameTagBadge>
          </dd>
        </div>
        <div>
          <dt>Release Date:</dt>
          <dd v-if="masterGame.releaseDate">{{ releaseDate }}</dd>
          <dd v-else>{{ masterGame.estimatedReleaseDate }} (Estimated)</dd>
        </div>
        <template v-if="masterGameYear">
          <div>
            <dt>Percent Published:</dt>
            <dd>{{ formatPercent(masterGameYear.eligiblePercentStandardGame, 1) }}</dd>
          </div>
          <div>
            <dt>Percent Counter Picked:</dt>
            <dd>{{ formatPercent(masterGameYear.adjustedPercentCounterPick, 1) }}</dd>
          </div>
          <div>
            <dt>Average Draft Position:</dt>
            <dd v-if="masterGameYear.averageDraftPosition">{{ formatScore(masterGameYear.averageDraftPosition, 1) }}</dd>
            <dd v-else>Undrafted</dd>
          </div>
          <div>
            <dt>Hype Factor:</dt>
            <dd v-if="masterGameYear.dateAdjustedHypeFactor">{{ formatScore(masterGameYear.dateAdjustedHypeFactor, 1) }}</dd>
            <dd v-else>Unhyped...</dd>
          </div>
          <div v-if="masterGameYear.projectedFantasyPoints">
            <dt v-if="!masterGameYear.criticScore">Projected Points:</dt>
            <dt v-else>Pre-Release Projected Points:</dt>
            <dd>~{{ formatScore(masterGameYear.projectedFantasyPoints, 1) }}</dd>
          </div>
        </template>
      </dl>

      <ul class="links" role="list">
        <li v-if="masterGame.openCriticID">
          <a :href="openCriticLink(masterGame)" target="_blank" class="fw-bold">
            OpenCritic Link
            <font-awesome-icon icon="external-link-alt" />
            <span class="visually-hidden">(opens in a new tab)</span>
          </a>
        </li>
        <li v-if="ggLink && (!masterGame.ggCoverArtFileName || hideImage)">
          <a :href="ggLink" target="_blank" class="fw-bold">
            GG| Link
            <font-awesome-icon icon="external-link-alt" />
            <span class="visually-hidden">(opens in a new tab)</span>
          </a>
        </li>
        <li>
          <router-link class="text-primary fw-bold" :to="{ name: 'mastergame', params: { mastergameid: masterGame.masterGameID } }">View full details</router-link>
        </li>
        <li>
          <router-link class="text-primary fw-bold" :to="{ name: 'masterGameChangeRequest', query: { mastergameid: masterGame.masterGameID } }">Suggest a correction</router-link>
        </li>
        <li v-if="isFactChecker">
          <router-link class="text-primary fw-bold" :to="{ name: 'masterGameEditor', params: { mastergameid: masterGame.masterGameID } }">Edit Master Game</router-link>
        </li>
      </ul>
    </div>
  </div>
</template>

<script lang="ts">
import { defineComponent, type PropType } from 'vue';
import { mapState } from 'pinia';
import { DateTime } from 'luxon';

import { MasterGameViewModel, MasterGameYearViewModel } from '@/api/clients';
import { useAuthStore } from '@/store/authStore';
import { formatPercent, formatScore } from '@/utilities/formatters';
import { getGGCoverArtLinkForGame, getGGLinkForGame } from '@/utilities/ggLinks';
import { openCriticLink } from '@/utilities/openCriticLinks';
import MasterGameTagBadge from '@/components/shared/masterGameTagBadge.vue';

export default defineComponent({
  components: {
    MasterGameTagBadge
  },
  props: {
    masterGame: { type: Object as PropType<MasterGameViewModel | MasterGameYearViewModel>, required: true },
    hideImage: { type: Boolean }
  },
  computed: {
    ...mapState(useAuthStore, ['isFactChecker']),
    masterGameYear(): MasterGameYearViewModel | null {
      return 'year' in this.masterGame ? this.masterGame : null;
    },
    ggCoverArtLink(): string | null {
      return getGGCoverArtLinkForGame(this.masterGame, 165);
    },
    ggLink(): string | null {
      return getGGLinkForGame(this.masterGame);
    },
    releaseDate(): string | null {
      if (!this.masterGame.releaseDate) {
        return null;
      }
      return DateTime.fromISO(this.masterGame.releaseDate).toFormat('MMMM dd, yyyy');
    }
  },
  methods: {
    formatPercent,
    formatScore,
    openCriticLink
  }
});
</script>
<style scoped>
.summary {
  display: flex;
  flex-direction: row;
  flex-wrap: wrap;
  justify-content: space-evenly;
  align-items: center;
  padding: 5px;
  gap: 10px;
  text-align: center;
}

.gg-image-area {
  display: flex;
  flex-direction: column;
  align-items: center;
}

.game-image {
  display: block;
  margin: auto;
  border-radius: 5%;
}

/* An attribution, so quieter than the links beside the art. */
.image-credit {
  margin-top: 4px;
  font-size: 0.8rem;
}

.game-description {
  max-width: 250px;
}

.game-name {
  text-align: center;
}

/* Each label and its value on one line, as running text. */
.details,
.links {
  margin: 0;
}

.details dt,
.details dd {
  display: inline;
  margin: 0;
}

.details dt {
  margin-right: 4px;
}

.links {
  padding: 0;
  list-style: none;
}
</style>
