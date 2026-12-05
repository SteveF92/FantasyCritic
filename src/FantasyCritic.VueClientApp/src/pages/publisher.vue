<template>
  <b-alert v-if="errorInfo" variant="danger" :model-value="true">{{ errorInfo }}</b-alert>
  <template v-else-if="publisher && leagueYear">
    <div v-if="isPlusUser" class="cover-art-mode-options">
      <b-button v-if="userIsPublisher" v-show="coverArtMode" variant="secondary" size="sm" @click="sharePublisher">
        <font-awesome-icon icon="share-alt" size="lg" />
        <span>Share</span>
      </b-button>
      <label for="coverArtModeToggle" class="form-label">Cover Art Mode</label>
      <toggleSwitch id="coverArtModeToggle" v-model="editableCoverArtMode" class="toggle" :labels="{ checked: 'On', unchecked: 'Off' }" />
    </div>
    <div v-show="!coverArtMode">
      <div class="publisher-header bg-secondary">
        <div class="publisher-summary">
          <div class="publisher-name-and-icon">
            <div v-if="publisher.publisherIcon && iconIsValid" class="publisher-icon">
              {{ publisher.publisherIcon }}
            </div>
            <div class="publisher-name-and-slogan">
              <h1 class="publisher-name">{{ publisher.publisherName }}</h1>
              <p v-if="publisher.publisherSlogan" class="publisher-slogan fs-3 fw-bold">"{{ publisher.publisherSlogan }}"</p>
            </div>
          </div>
          <dl class="label-value-list fs-5">
            <div>
              <dt>Player Name:</dt>
              <dd>{{ publisher.playerName }}</dd>
            </div>
            <div>
              <dt>League:</dt>
              <dd>
                <router-link :to="{ name: 'league', params: { leagueid: publisher.leagueID, year: publisher.year } }">{{ publisher.leagueName }}</router-link>
              </dd>
            </div>
            <div>
              <dt>Budget:</dt>
              <dd>{{ formatCurrency(publisher.budget, 0) }}</dd>
            </div>
            <div>
              <dt>Will Release Games Dropped:</dt>
              <dd>{{ getDropStatus(publisher.willReleaseGamesDropped, publisher.willReleaseDroppableGames) }}</dd>
            </div>
            <div>
              <dt>Will Not Release Games Dropped:</dt>
              <dd>{{ getDropStatus(publisher.willNotReleaseGamesDropped, publisher.willNotReleaseDroppableGames) }}</dd>
            </div>
            <div>
              <dt>"Any Unreleased" Games Dropped:</dt>
              <dd>{{ getDropStatus(publisher.unrestrictedReleaseStatusGamesDropped, publisher.unrestrictedReleaseStatusDroppableGames) }}</dd>
            </div>
            <div>
              <dt>Super Drops Available:</dt>
              <dd>{{ publisher.superDropsAvailable }}</dd>
            </div>
          </dl>
        </div>
      </div>

      <div v-if="!leagueYear.league.publicLeague && !(publisher.userIsInLeague || publisher.outstandingInvite)" class="alert alert-warning">You are viewing a private league.</div>

      <b-alert v-if="moveGameError" variant="danger" :model-value="true">{{ moveGameError }}</b-alert>

      <div v-if="hasIneligibleGame && !allowMoveIntoIneligible" class="alert alert-warning">
        <p>{{ referToPlayer('You have', 'This player has') }} games in ineligible slots. There are a few reasons this could happen.</p>
        <ul>
          <li>A game's tags changed after a correction was made.</li>
          <li>{{ referToPlayer('You', 'They') }} picked up a game and there were no eligible slots it could fit in.</li>
          <li v-if="leagueYear.settings.hasSpecialSlots">
            {{ referToPlayer('You', 'They') }} intentionally moved a game into a slot it's not eligible for. This used to be possible but no longer is.
          </li>
        </ul>

        <p>The options going forward are:</p>
        <ul>
          <li v-if="leagueYear.settings.hasSpecialSlots">{{ referToPlayer('You', 'They') }} can reorganize {{ referToPlayer('your', 'their') }} games so everything is eligible.</li>
          <li>The league manager can override a game's tags if the league disagrees with the tags the site decided.</li>
          <li>{{ referToPlayer('You', 'They') }} can drop the game (depending on the league settings).</li>
          <li>The league could decide to give {{ referToPlayer('you', 'them') }} a "free drop" regardless of the league settings if they decide that this game should not be eligible.</li>
          <li>{{ referToPlayer('You', 'They') }} could trade the game to another player.</li>
        </ul>

        <p v-if="leagueYear.settings.hasSpecialSlots">
          Generally speaking, players should always be putting their games into slots they are eligible for. Intentionally keeping games in ineligible slots in order to free up 'more valuable' slots
          is outside of the spirit of Fantasy Critic.
        </p>
      </div>

      <div class="table-options">
        <b-button v-if="!sortOrderMode && leagueYear.settings.hasSpecialSlots && userIsPublisher && !moveMode" variant="info" @click="enterMoveMode">Move Games</b-button>
        <b-button v-if="!sortOrderMode && leagueYear.settings.hasSpecialSlots && moveMode" variant="secondary" :disabled="confirmingPositions" @click="cancelMoveMode">Cancel Movement</b-button>
        <b-button v-if="!sortOrderMode && leagueYear.settings.hasSpecialSlots && moveMode" variant="success" :disabled="confirmingPositions" @click="confirmPositions">Confirm Positions</b-button>
        <template v-if="!moveMode && isPlusUser">
          <b-form-checkbox v-show="sortOrderMode && hasFormerGames" v-model="editableIncludeRemovedInSorted">Include Dropped Games</b-form-checkbox>
          <label for="sortModeToggle" class="visually-hidden">Sort Mode</label>
          <toggleSwitch id="sortModeToggle" v-model="editableSortOrderMode" class="toggle" :labels="{ checked: 'Sort Mode', unchecked: 'Slot Mode' }" :width="107" />
        </template>
      </div>

      <playerGameTable></playerGameTable>
    </div>

    <div v-show="coverArtMode" class="cover-art-container">
      <div id="full-cover-art-view" :class="{ 'full-cover-art-view-render-mode': renderingSnapshot }">
        <div class="cover-art-view-publisher-info">
          <div class="publisher-name-and-icon">
            <div v-if="publisher.publisherIcon && iconIsValid" class="publisher-icon">
              {{ publisher.publisherIcon }}
            </div>
            <div class="publisher-name">
              <h1>{{ publisher.publisherName }}</h1>
            </div>
          </div>
          <dl class="label-value-list fs-4 mb-0">
            <div>
              <dt>Player Name:</dt>
              <dd>{{ publisher.playerName }}</dd>
            </div>
            <div>
              <dt>League:</dt>
              <dd>{{ publisher.leagueName }}</dd>
            </div>
          </dl>
        </div>
        <publisherCoverView></publisherCoverView>
        <div class="logo-container">
          <span class="gg-note">
            Images provided by
            <a href="https://ggapp.io/" target="_blank">
              <img src="@/assets/gg-logo.png" alt="STEVEWRITES" />
            </a>
          </span>
          <div v-show="renderingSnapshot">
            <img src="@/assets/cover-art-mode-watermark.png" alt="" />
          </div>
        </div>
      </div>
    </div>

    <div v-if="previousPublisher && nextPublisher" class="row">
      <div class="col-md-12 col-lg-5">
        <b-button class="publisher-nav" variant="primary" :to="{ name: 'publisher', params: { publisherid: previousPublisher.publisherID } }">
          Previous Publisher - {{ previousPublisher.publisherName }}
        </b-button>
      </div>
      <div class="col-md-12 col-lg-5 offset-lg-2">
        <b-button class="publisher-nav" variant="primary" :to="{ name: 'publisher', params: { publisherid: nextPublisher.publisherID } }">Next Publisher - {{ nextPublisher.publisherName }}</b-button>
      </div>
    </div>
  </template>
  <loadingSpinner v-else />
</template>

<script lang="ts">
import { defineComponent } from 'vue';
import { mapState } from 'pinia';

import type { PublisherViewModel } from '@/api/clients';
import { publisherIconIsValid } from '@/globalFunctions';
import { useAuthStore } from '@/store/authStore';
import { usePublisherStore } from '@/store/publisherStore';
import { formatCurrency } from '@/utilities/formatters';
import { shareElementAsImage } from '@/utilities/shareImage';
import LoadingSpinner from '@/components/generic/loadingSpinner.vue';
import ToggleSwitch from '@/components/generic/toggleSwitch.vue';
import PlayerGameTable from '@/components/league/gameTables/playerGameTable.vue';
import PublisherCoverView from '@/components/league/gameTables/publisherCoverView.vue';

definePage({
  name: 'publisher',
  path: '/publisher/:publisherid',
  meta: {
    title: 'Publisher',
    isPublic: true
  },
  props: true
});

interface PublisherData {
  renderingSnapshot: boolean;
  confirmingPositions: boolean;
}

export default defineComponent({
  components: {
    PlayerGameTable,
    ToggleSwitch,
    PublisherCoverView,
    LoadingSpinner
  },
  props: {
    publisherid: { type: String, required: true }
  },
  data(): PublisherData {
    return {
      renderingSnapshot: false,
      confirmingPositions: false
    };
  },
  computed: {
    ...mapState(useAuthStore, ['isPlusUser']),
    ...mapState(usePublisherStore, [
      'publisher',
      'leagueYear',
      'moveMode',
      'sortOrderMode',
      'coverArtMode',
      'includeRemovedInSorted',
      'userIsPublisher',
      'hasFormerGames',
      'moveGameError',
      'errorInfo'
    ]),
    iconIsValid(): boolean {
      return publisherIconIsValid(this.publisher?.publisherIcon);
    },
    hasIneligibleGame(): boolean {
      return (this.publisher?.gameSlots ?? []).some((x) => !x.gameMeetsSlotCriteria);
    },
    allowMoveIntoIneligible(): boolean {
      return this.leagueYear?.settings.allowMoveIntoIneligible ?? false;
    },
    editableSortOrderMode: {
      get(): boolean {
        return this.sortOrderMode;
      },
      set(value: boolean): void {
        const publisherStore = usePublisherStore();
        publisherStore.setSortOrderMode(value);
      }
    },
    editableCoverArtMode: {
      get(): boolean {
        return this.coverArtMode;
      },
      set(value: boolean): void {
        const publisherStore = usePublisherStore();
        publisherStore.setCoverArtMode(value);
      }
    },
    editableIncludeRemovedInSorted: {
      get(): boolean {
        return this.includeRemovedInSorted;
      },
      set(value: boolean): void {
        const publisherStore = usePublisherStore();
        publisherStore.setIncludeRemovedInSorted(value);
      }
    },
    nextPublisher(): PublisherViewModel | null {
      const publisher = this.publisher;
      if (!this.leagueYear || !publisher || this.leagueYear.publishers.length < 2) {
        return null;
      }

      let nextPublisher = this.leagueYear.publishers.filter((x) => x.draftPosition === publisher.draftPosition + 1)[0];
      if (!nextPublisher) {
        nextPublisher = this.leagueYear.publishers[0];
      }
      return nextPublisher;
    },
    previousPublisher(): PublisherViewModel | null {
      const publisher = this.publisher;
      if (!this.leagueYear || !publisher || this.leagueYear.publishers.length < 2) {
        return null;
      }
      let previousPublisher = this.leagueYear.publishers.filter((x) => x.draftPosition === publisher.draftPosition - 1)[0];
      if (!previousPublisher) {
        previousPublisher = this.leagueYear.publishers[this.leagueYear.publishers.length - 1];
      }
      return previousPublisher;
    }
  },
  watch: {
    async publisherid() {
      await this.initializePage();
    }
  },
  async created() {
    await this.initializePage();
  },
  methods: {
    formatCurrency,
    async initializePage(): Promise<void> {
      const publisherStore = usePublisherStore();
      await publisherStore.initializePublisherPage(this.publisherid);
    },
    getDropStatus(dropped: number, droppable: number): string {
      if (!droppable) {
        return 'N/A';
      }
      if (droppable === -1) {
        return dropped + '/' + '\u221E';
      }
      return dropped + '/' + droppable;
    },
    referToPlayer(publisherText: string, notPublisherText: string): string {
      if (this.userIsPublisher) {
        return publisherText;
      }

      return notPublisherText;
    },
    enterMoveMode(): void {
      const publisherStore = usePublisherStore();
      publisherStore.enterMoveMode();
    },
    cancelMoveMode(): void {
      const publisherStore = usePublisherStore();
      publisherStore.cancelMoveMode();
    },
    async confirmPositions(): Promise<void> {
      const publisherStore = usePublisherStore();
      this.confirmingPositions = true;
      try {
        await publisherStore.confirmPositions();
      } finally {
        this.confirmingPositions = false;
      }
    },
    async sharePublisher(): Promise<void> {
      const viewport = document.querySelector('meta[name=viewport]');
      const elementToSnapshot: HTMLElement | null = document.querySelector('#full-cover-art-view');
      if (!viewport || !elementToSnapshot) {
        throw new Error('Could not share publisher.');
      }

      const originalViewport = viewport.getAttribute('content') ?? 'width=device-width';
      this.renderingSnapshot = true;
      viewport.setAttribute('content', 'width=1920');
      try {
        await this.$nextTick();
        await new Promise((resolve) => requestAnimationFrame(resolve));
        await shareElementAsImage(elementToSnapshot, 'myPublisher.png', 'My Fantasy Critic Publisher', 2);
      } finally {
        this.renderingSnapshot = false;
        viewport.setAttribute('content', originalViewport);
      }
    }
  }
});
</script>

<style scoped>
.publisher-header {
  margin: 10px 0 1rem;
  border: 1px solid rgba(var(--bs-primary-rgb), 0.35);
  border-radius: 8px;
  padding: 5px 10px;
  display: flex;
  flex-wrap: wrap;
  column-gap: 1rem;
}

.publisher-header .publisher-name-and-icon {
  column-gap: 1rem;
  margin-bottom: 0.5rem;
}

.publisher-header .publisher-icon {
  font-size: 75px;
  line-height: 1;
}

.publisher-name-and-slogan {
  min-width: 0;
}

.publisher-name-and-slogan h1,
.publisher-name-and-slogan p {
  margin-bottom: 0;
}

.publisher-summary {
  flex: 1 1 0;
  min-width: 0;
}

.publisher-summary .label-value-list div {
  flex-wrap: wrap;
}

.publisher-name-and-icon {
  display: flex;
  align-items: center;
}

.publisher-name {
  display: block;
  max-width: 100%;
  word-wrap: break-word;
}

.publisher-icon {
  font-size: 100px;
}

.cover-art-mode-options {
  margin-top: 10px;
  margin-bottom: 10px;
  display: flex;
  justify-content: flex-end;
  align-items: center;
  gap: 5px;
}

.cover-art-mode-options label {
  margin: 0;
}

.table-options {
  display: flex;
  justify-content: flex-end;
  align-items: center;
  margin-bottom: 10px;
  gap: 5px;
}

.toggle {
  margin: 0;
}

.cover-art-container {
  display: flex;
  justify-content: center;
}

#full-cover-art-view {
  background: #222222;
  border-radius: 5px;
  padding: 10px;
}

.full-cover-art-view-render-mode {
  border-radius: 0 !important;
}

.gg-note {
  font-size: 20px;
  font-weight: bolder;
}

.cover-art-view-publisher-info {
  display: flex;
  justify-content: space-between;
  align-items: center;
  flex-wrap: wrap;
}

.logo-container {
  margin-top: 10px;
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.publisher-nav {
  margin-top: 5px;
  width: 100%;
}
</style>
